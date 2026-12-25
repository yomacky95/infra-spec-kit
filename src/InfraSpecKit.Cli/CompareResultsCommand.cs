using System.CommandLine;
using System.Text.Json;
using InfraSpecKit.Cli.Azure;
using InfraSpecKit.Cli.Html;
using InfraSpecKit.Core;
using static InfraSpecKit.Cli.LocalFiles;

namespace InfraSpecKit.Cli;

internal static class CompareResultsCommand
{
    internal const string ReplayUsage = "Snapshot replay requires --before-snapshot <file.json> --after-snapshot <file.json> --previous-design <file.yaml> --design <file.yaml> without Azure mappings.";

    internal static Command Create(Argument<string> before, Argument<string> after, Option<string> format,
        Option<string> report, Option<string> catalog, Option<string> version, TextWriter output, TextWriter error)
    {
        var design = new Option<string>("--design") { Required = true, Description = "Design used for both tests or the latest test." };
        var previous = new Option<string>("--previous-design") { Description = "First design. Required for snapshot replay, even if unchanged." };
        var beforeSnapshot = new Option<string>("--before-snapshot") { Description = "Replay the first test offline. Requires --after-snapshot and both designs." };
        var afterSnapshot = new Option<string>("--after-snapshot") { Description = "Replay the second test offline. Use with --before-snapshot, without Azure mappings." };
        var left = new Option<string>("--before-bindings") { Description = "First local Azure mapping. No authentication or HTTP." };
        var right = new Option<string>("--after-bindings") { Description = "Second local Azure mapping. Use with --before-bindings." };
        var command = new Command("compare-results", "Compare two saved test --evidence files offline, in chronological order. " +
            "--catalog adds current design labels to --report only. --catalog-version requires --catalog.")
            { before, after, design, previous, beforeSnapshot, afterSnapshot, left, right, format, report, catalog, version };
        command.Validators.Add(parse =>
        {
            if ((parse.GetValue(left) is null) != (parse.GetValue(right) is null))
                parse.AddError("Provide both mappings or neither.");
            if ((parse.GetValue(beforeSnapshot) is not null || parse.GetValue(afterSnapshot) is not null) &&
                (parse.GetValue(beforeSnapshot) is null || parse.GetValue(afterSnapshot) is null ||
                 parse.GetValue(previous) is null || parse.GetValue(left) is not null || parse.GetValue(right) is not null))
                parse.AddError(ReplayUsage);
            if (parse.GetValue(catalog) is not null && parse.GetValue(report) is null)
                parse.AddError("--catalog requires --report.");
        });
        command.SetAction(parse =>
        {
            string message = "Cannot read the current design.";
            try
            {
                var yaml = ReadUtf8(parse.GetValue(design)!);
                message = "Check the first test evidence and its design.";
                var a = RecordedRun.Read(parse.GetValue(previous) is { } path ? ReadUtf8(path) : yaml,
                    ReadUtf8(parse.GetValue(before)!));
                message = "Check the second test evidence and its design.";
                var b = RecordedRun.Read(yaml, ReadUtf8(parse.GetValue(after)!));
                if (parse.GetValue(beforeSnapshot) is { } firstSnapshot && parse.GetValue(afterSnapshot) is { } secondSnapshot)
                {
                    message = "Cannot reproduce the first test. Check --previous-design, --before-snapshot and the first snapshot evidence.";
                    if (a.Source != "snapshot" || !a.MatchesSnapshot(ReadUtf8(firstSnapshot)))
                        throw new InvalidDataException();
                    message = "Cannot reproduce the second test. Check --design, --after-snapshot and the second snapshot evidence.";
                    if (b.Source != "snapshot" || !b.MatchesSnapshot(ReadUtf8(secondSnapshot)))
                        throw new InvalidDataException();
                }

                HashSet<string>? same = null;
                if (parse.GetValue(left) is { } bindings)
                {
                    message = "Check both local Azure mappings and evidence sources.";
                    var first = Endpoints(a, bindings);
                    var second = Endpoints(b, parse.GetValue(right)!);
                    same = first.Keys.Where(id => first[id] == second.GetValueOrDefault(id)).ToHashSet(StringComparer.Ordinal);
                }

                message = "Cannot compare the recorded checks.";
                var comparison = ResultComparison.Compare(a, b, same);
                if (parse.GetValue(report) is { } destination)
                {
                    message = "Check the local catalog and the requested catalog version.";
                    var labels = parse.GetValue(catalog) is { } file
                        ? ComparisonLabels.Prepare(yaml, ReadCatalogs(file, out _), parse.GetValue(version))
                        : null;
                    message = "Cannot create report. Specify a new local .html file.";
                    CheckDestination(destination, ".html");
                    Save(destination, stream => ResultComparisonRenderer.Write(comparison, stream, labels));
                }
                message = "Cannot write comparison.";
                if (parse.GetValue(format) == "json")
                    output.WriteLine(JsonSerializer.Serialize(comparison, JsonSerializerOptions.Web));
                else
                    WriteText(comparison, output);

                if (comparison.Changes.Any(c => c.Before?.Status == CheckStatus.ERROR || c.After?.Status == CheckStatus.ERROR))
                    return 2;
                var counts = comparison.Summary;
                return counts.NewFailures + counts.ContinuingFailures + counts.Incomparable > 0 ? 1 : 0;
            }
            catch (Exception)
            {
                error.WriteLine(message);
                return 2;
            }
        });
        return command;
    }

    private static Dictionary<string, string> Endpoints(RecordedRun run, string file)
    {
        if (run.Source != "azure")
            throw new InvalidDataException();
        var endpoints = ArmBindings.Resolve(run.Tests, ReadUtf8(file)) ?? throw new InvalidDataException();
        return run.Tests.Index().ToDictionary(x => x.Item.Id, x => endpoints[x.Index].OriginalString, StringComparer.Ordinal);
    }

    private static void WriteText(ResultComparison comparison, TextWriter output)
    {
        static string Show(RecordedOutcome? item) => item is null ? "-" : $"{item.Status} ({item.Reason})";
        var s = comparison.Summary;
        output.WriteLine($"Results {comparison.BeforeSource} -> {comparison.AfterSource} | new {s.NewFailures} | continuing {s.ContinuingFailures} | resolved {s.Resolved} | passing {s.UnchangedPasses} | incomparable {s.Incomparable}");
        foreach (var change in comparison.Changes.Where(c => c.Kind != "unchangedPass"))
        {
            var assertion = change.AssertionId is null ? "" : $" [{change.AssertionId}]";
            var reason = change.Reason is null ? "" : $" | {change.Reason}";
            output.WriteLine(Program.PlainText($"{change.Kind} | {change.ResourceId ?? "-"}{assertion} {change.Path} | {Show(change.Before)} -> {Show(change.After)}{reason}"));
        }
    }
}
