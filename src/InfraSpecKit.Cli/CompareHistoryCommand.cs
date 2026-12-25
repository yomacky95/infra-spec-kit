using System.CommandLine;
using System.Text.Json;
using InfraSpecKit.Core;
using static InfraSpecKit.Cli.LocalFiles;

namespace InfraSpecKit.Cli;

internal static class CompareHistoryCommand
{
    internal static Command Create(Option<string> format, Option<string> report, TextWriter output, TextWriter error)
    {
        var list = new Argument<string>("runs.json") { Description = "Ordered manifest of three or more snapshot runs. Include snapshot for every run to replay." };
        var keys = CompareResultsCommand.MatchKeys();
        var markdown = CompareResultsCommand.Markdown();
        var command = new Command("compare-history", "Compare each adjacent pair of snapshot test runs offline.")
            { list, format, report, keys, markdown };
        command.SetAction(parse =>
        {
            string message = "Check the local manifest. Specify at least three runs with design and evidence, and snapshots for all runs or none.";
            try
            {
                var path = parse.GetValue(list)!;
                var keyed = parse.GetValue(keys);
                using var manifest = StrictJson.Parse(ReadUtf8(path));
                string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
                var root = manifest.RootElement;
                var entries = root.GetProperty("runs");
                if (root.EnumerateObject().Count() != 1 || entries.GetArrayLength() < 3)
                    throw new InvalidDataException();
                bool replay = keyed || entries[0].TryGetProperty("snapshot", out _);
                var runs = new List<RecordedRun>();
                var verified = new List<ReplayedRun>();
                foreach (var entry in entries.EnumerateArray())
                {
                    message = $"Check run {runs.Count + 1}. Only snapshot evidence is supported. Replay requires matching snapshots for every run.";
                    if (entry.EnumerateObject().Count() != (replay ? 3 : 2))
                        throw new InvalidDataException();
                    var run = RecordedRun.Read(Read("design"), Read("evidence"));
                    if (run.Source != "snapshot")
                        throw new InvalidDataException();
                    if (replay)
                        verified.Add(new(run, Read("snapshot")));
                    runs.Add(run);

                    string Read(string field)
                    {
                        var relative = entry.GetProperty(field).GetString();
                        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) ||
                            relative.Contains(':') || relative.Contains('\\') || relative.Split('/').Contains(".."))
                            throw new InvalidDataException();
                        return ReadUtf8(Path.GetFullPath(relative, directory));
                    }
                }

                message = "Cannot compare history or create reports. Specify new local .html and .md files.";
                var intervals = new List<ComparisonReview>();
                for (int i = 1; i < runs.Count; i++)
                    intervals.Add(new(keyed ? ResultComparison.CompareByKey(verified[i - 1], verified[i])
                        : ResultComparison.Compare(runs[i - 1], runs[i])));
                ComparisonReview.SaveReports(intervals, parse.GetValue(report), parse.GetValue(markdown),
                    statuses: runs.Select(run => run.Status).ToArray());
                if (parse.GetValue(format) == "json")
                {
                    output.WriteLine(JsonSerializer.Serialize(new
                    {
                        Runs = runs.Select(run => new { run.Status, run.Summary }),
                        Intervals = intervals.Select(review => review.Project(keyed))
                    }, JsonSerializerOptions.Web));
                }
                else
                {
                    foreach (var (index, run) in runs.Index())
                        output.WriteLine($"Run {index + 1} | {run.Status} | pass {run.Summary.Pass} | fail {run.Summary.Fail} | skip {run.Summary.Skip} | error {run.Summary.Error}");
                    foreach (var (index, review) in intervals.Index())
                    {
                        output.WriteLine($"Interval {index + 1} -> {index + 2}");
                        CompareResultsCommand.WriteText(review.Result, output);
                    }
                }
                return intervals.Max(i => i.ExitCode);
            }
            catch (Exception)
            {
                error.WriteLine(message);
                return 2;
            }
        });
        return command;
    }
}
