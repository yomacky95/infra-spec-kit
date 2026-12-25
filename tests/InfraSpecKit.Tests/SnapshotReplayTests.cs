using System.Text.Json.Nodes;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ResultComparisonTests
{
    private const string SkipWidget = """{"resources":{},"skipped":["widget"]}""";
    private const string MissingWidget = """{"resources":{}}""";

    [Fact]
    public void ReplayChecksOutcomesNotTheIdentityOfTheFiles()
    {
        var yaml = Read("widgets.yaml");
        var original = Read("offline/widgets.json");
        var drift = original.Replace("\"capacity\": 0", "\"capacity\": 10");
        var evidence = Record(yaml, drift);
        var run = RecordedRun.Read(yaml, evidence);

        Assert.True(run.MatchesSnapshot(drift));
        Assert.True(run.MatchesSnapshot(drift.Replace("10", "20"))); // Same outcome, different input.
        Assert.False(run.MatchesSnapshot(original.Replace("false", "true"))); // Same totals, different path.
        Assert.False(run.MatchesSnapshot(drift.Replace("10", "null"))); // Same path, different reason.
        Assert.False(RecordedRun.Read(yaml.Replace("capacity: 0", "capacity: 10"), evidence).MatchesSnapshot(drift));
        Assert.True(RecordedRun.Read(yaml.Replace("capacity: 0", "capacity: 20"), evidence).MatchesSnapshot(drift));
        Assert.False(RecordedRun.Read(yaml, evidence.Replace("\"snapshot\"", "\"azure\"")).MatchesSnapshot(drift));
    }

    [Fact]
    public void ReplayIncludesAssertionsAndIgnoresRecordOrder()
    {
        var yaml = Read("storage.yaml");
        var snapshot = Read("offline/storage.json");
        var evidence = JsonNode.Parse(Record(yaml, snapshot))!;
        var checks = evidence["result"]!["checks"]!.AsArray();
        var first = checks[0];
        checks.RemoveAt(0);
        checks.Add(first);
        var run = RecordedRun.Read(yaml, evidence.ToJsonString());
        Assert.True(run.MatchesSnapshot(snapshot));
        Assert.False(run.MatchesSnapshot(snapshot.Replace("Owner", "Other")));
    }

    [Fact]
    public void ReplayPreservesMultiplicityEvenWhenMaskedPathsCollide()
    {
        var yaml = Read("widgets.yaml").Replace("capacity: 0",
            "password: {hidden-a: 1, hidden-b: 2, hidden-c: 3}\n        token: {hidden-d: 4, hidden-e: 5, hidden-f: 6}");
        var input = Read("offline/widgets.json").Replace("\"capacity\": 0",
            """
            "password": {"hidden-a":1,"hidden-b":2,"hidden-c":0}, "token": {"hidden-d":4,"hidden-e":0,"hidden-f":0}
            """);
        var run = RunSnapshot(yaml, input);
        Assert.True(run.MatchesSnapshot(input));
        var swapped = input.Replace("\"hidden-b\":2", "\"hidden-b\":0").Replace("\"hidden-e\":0", "\"hidden-e\":5");
        var old = OfflineTest.Run(yaml, input);
        var next = OfflineTest.Run(yaml, swapped);
        Assert.Equal(old.Summary, next.Summary);
        Assert.True(old.Checks.ToHashSet().SetEquals(next.Checks));
        Assert.False(run.MatchesSnapshot(swapped));
        Assert.Contains(ResultComparison.Compare(run, run).Changes, c => c.Reason == "ambiguous");
        File.WriteAllText(Local("design.yaml"), yaml);
        File.WriteAllText(Local("evidence.json"), Record(yaml, input));
        File.WriteAllText(Local("input.json"), input);
        string[] args = ["compare-results", Local("evidence.json"), Local("evidence.json"),
            "--design", Local("design.yaml"), "--previous-design", Local("design.yaml"), "--format", "json",
            "--before-snapshot", Local("input.json"), "--after-snapshot", Local("input.json")];
        Assert.Contains(Parse(Run(1, args)).Changes, c => c.Reason == "ambiguous");
        File.WriteAllText(Local("input.json"), swapped);
        RejectReplay("first", args);
    }

    [Theory]
    [InlineData(SkipWidget, true)]
    [InlineData(MissingWidget, false)]
    [InlineData("{}", false)]
    [InlineData("""{"resources":{},"resources":{}}""", false)]
    public void OnlyExplicitExclusionCanReproduceAnUnavailableWidget(string snapshot, bool matches)
    {
        var run = RunSnapshot(Read("widgets.yaml"), snapshot);
        Assert.Equal(matches, run.MatchesSnapshot(snapshot));
        Assert.False(run.MatchesSnapshot(Read("offline/widgets.json")));
    }

    [Theory]
    [InlineData("widgets", 0)]
    [InlineData("storage", 0)]
    [InlineData("keyed-arrays", 1)]
    public void ReplayKeepsTextJsonAndHtmlIncludingArrayBlockers(string sample, int exit)
    {
        var design = Sample(sample + ".yaml");
        var snapshot = Sample($"offline/{sample}.json");
        var evidence = Local("record.json");
        Run(0, "test", design, "--snapshot", snapshot, "--baseline", design, "--evidence", evidence);
        string[] args = ["compare-results", evidence, evidence, "--design", design];
        string[] replay = ["--previous-design", design, "--before-snapshot", snapshot, "--after-snapshot", snapshot];
        Assert.Equal(Run(exit, args), Run(exit, [.. args, .. replay]));
        string[] json = [.. args, "--format", "json"];
        if (sample == "storage")
            json = [.. json, "--catalog", Sample("catalogs")];
        var expected = Run(exit, [.. json, "--report", Local("normal.html")]);
        var actual = Run(exit, [.. json, .. replay, "--report", Local("checked.html")]);
        Assert.Equal(expected, actual);
        Assert.Equal(File.ReadAllText(Local("normal.html")), File.ReadAllText(Local("checked.html")));
        if (sample == "storage")
            Assert.Contains("HTTPS の必須化", File.ReadAllText(Local("checked.html")));
        if (sample == "keyed-arrays")
            Assert.Contains(Parse(actual).Changes, c => c.Reason == "array");
    }

    [Fact]
    public void ReplayGuardsBothInputsBeforeProducingAnyReport()
    {
        var design = Sample("widgets.yaml");
        var fixedInput = Sample("offline/widgets.json");
        var drift = Local("hidden-drift.json");
        var revised = Local("revised.yaml");
        var a = Local("before.json");
        var b = Local("after.json");
        File.WriteAllText(drift, Read("offline/widgets.json").Replace("\"capacity\": 0", "\"capacity\": 10"));
        File.WriteAllText(revised, Read("widgets.yaml").Replace("capacity: 0", "capacity: 10"));
        Run(1, "test", design, "--snapshot", drift, "--evidence", a);
        Run(0, "test", revised, "--snapshot", drift, "--evidence", b);
        string[] inputs = [a, b, design, revised, drift, fixedInput];
        var originals = inputs.Select(File.ReadAllText).ToArray();
        string[] args = ["compare-results", a, b, "--design", revised, "--format", "json"];
        string[] pair = ["--before-snapshot", drift, "--after-snapshot", drift];
        Assert.Equal(1, Parse(Run(0, args)).Summary.Resolved);
        RejectReplay("previous-design", [.. args, .. pair]);
        RejectReplay("first", [.. args, "--previous-design", revised, .. pair]);
        RejectReplay("second", [.. args, "--previous-design", design, "--before-snapshot", drift, "--after-snapshot", fixedInput]);
        string[] full = [.. args, "--previous-design", design, .. pair];
        var checkedResult = Parse(Run(1, full));
        Assert.Equal(0, checkedResult.Summary.Resolved);
        Assert.Contains(checkedResult.Changes, c => c.Reason == "definitionChanged");
        RejectReplay("Azure", [.. full, "--before-bindings", drift, "--after-bindings", drift]);
        var report = Local("existing.html");
        File.WriteAllText(report, "keep");
        Assert.Empty(Run(2, [.. full, "--report", report]));
        Assert.Equal("keep", File.ReadAllText(report));
        Assert.Equal(originals, inputs.Select(File.ReadAllText).ToArray());
    }

    [Fact]
    public void ReplayRejectsInvalidInputsAndDoesNotReclassifySkips()
    {
        var yaml = Read("widgets.yaml");
        var data = Read("offline/widgets.json");
        var snapshot = Sample("offline/widgets.json");
        var a = Local("a.json");
        var b = Local("b.json");
        var other = Local("hidden-other.json");
        var design = Sample("widgets.yaml");
        File.WriteAllText(a, Record(yaml, data));
        File.WriteAllText(b, Record(yaml, SkipWidget));
        string[] args = ["compare-results", a, b, "--design", design, "--previous-design", design];
        string[] both = [.. args, "--before-snapshot", snapshot, "--after-snapshot", other];
        RejectReplay("after-snapshot", [.. args, "--before-snapshot", snapshot]);
        RejectReplay("before-snapshot", [.. args, "--after-snapshot", other]);
        RejectReplay("second", both);
        RejectReplay("first", [.. args, "--before-snapshot", "https://hidden-host/private", "--after-snapshot", snapshot]);
        File.WriteAllText(other, SkipWidget);
        Assert.Equal(Run(1, args), Run(1, both));
        File.WriteAllText(other, MissingWidget);
        File.WriteAllText(b, Record(yaml, MissingWidget));
        Assert.NotEmpty(Run(2, args));
        RejectReplay("second", both);
        File.WriteAllText(b, Record(yaml, data).Replace("\"snapshot\"", "\"azure\""));
        RejectReplay("second", both);
        File.WriteAllText(b, "hidden-invalid");
        RejectReplay("second", both);
        var diff = Local("diff.json");
        Run(0, "diff", design, design, "--evidence", diff);
        File.Copy(diff, b, true);
        RejectReplay("second", both);
        File.WriteAllText(b, Record(yaml, data));
        File.WriteAllText(other, """{"resources":{},"resources":{"hidden-value":{}}}""");
        RejectReplay("second", both);
        File.WriteAllText(other, data.Replace("false", "true"));
        File.WriteAllText(b, Record(yaml, data.Replace("\"capacity\": 0", "\"capacity\": 1")));
        RejectReplay("second", both);
    }

    private void RejectReplay(string hint, string[] args)
    {
        var report = Local("hidden-report.html");
        using var output = new StringWriter();
        using var error = new StringWriter();
        bool called = false;
        int exit = Program.Run([.. args, "--report", report], output, error, (_, _) =>
        {
            called = true;
            throw new InvalidOperationException();
        });
        Assert.False(called);
        Assert.Equal(2, exit);
        Assert.Empty(output.ToString());
        Assert.Contains(hint, error.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hidden-", error.ToString());
        Assert.DoesNotContain(directory, error.ToString());
        Assert.False(File.Exists(report));
    }
}
