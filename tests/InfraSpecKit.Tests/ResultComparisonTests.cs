using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ResultComparisonTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(directory, true);
    private string Local(string name) => Path.Combine(directory, name);
    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);
    private static string Read(string name) => File.ReadAllText(Sample(name));

    private static string Run(int expected, params string[] arguments)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(arguments, output, error, (_, _) => throw new InvalidOperationException("unexpected Azure call"));
        Assert.Equal(expected, exit);
        Assert.DoesNotContain("hidden-", output.ToString() + error);
        if (expected == 2 && output.ToString() == "")
            Assert.NotEmpty(error.ToString());
        else
            Assert.Empty(error.ToString());
        return output.ToString();
    }

    private static string Record(string yaml, string snapshot) =>
        JsonSerializer.Serialize(new
        {
            source = "snapshot",
            design = ReviewPlan.Prepare(yaml, null),
            result = OfflineTest.Run(yaml, snapshot)
        }, JsonSerializerOptions.Web);

    private static RecordedRun RunSnapshot(string yaml, string snapshot) =>
        RecordedRun.Read(yaml, Record(yaml, snapshot));

    private static ResultComparison Parse(string json)
    {
        var document = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(TestSchemas.Load("result-comparison").Evaluate(document).IsValid);
        return document.Deserialize<ResultComparison>(JsonSerializerOptions.Web)!;
    }

    [Fact]
    public void EqualFailureCountsCanHideANewFailureAndAResolution()
    {
        var design = Sample("targets.yaml");
        var before = Local("before.json");
        var after = Local("after.json");
        var html = Local("report.html");
        Run(1, "test", design, "--snapshot", Sample("offline/targets-drift.json"), "--evidence", before,
            "--baseline", Sample("change-history.yaml"));
        Run(1, "test", design, "--snapshot", Sample("offline/targets-next.json"), "--evidence", after);
        string[] args = ["compare-results", before, after, "--design", design];
        var json = Run(1, [.. args, "--format", "json", "--report", html]);
        var result = Parse(json);
        Assert.Equal(new ChangeSummary(1, 1, 1, 5, 1), result.Summary);
        Assert.Contains(result.Changes, c => c.Kind == "resolved" && c.AssertionId == "TAG-001" && c.Before?.Reason == "notFound");
        Assert.Contains(result.Changes, c => c.Kind == "newFailure" && c.Path.EndsWith("/supportsHttpsTrafficOnly"));
        Assert.Contains(result.Changes, c => c.Kind == "continuingFailure" && c.Path.EndsWith("/allowBlobPublicAccess"));
        Assert.Contains(result.Changes, c => c.Reason == "notEvaluated" && c.After?.Status == CheckStatus.SKIP);
        Assert.Equal(json, Run(1, [.. args, "--format", "json"]));
        var text = Run(1, args);
        Assert.Contains("new 1 | continuing 1 | resolved 1 | passing 5 | incomparable 1", text);
        Assert.DoesNotContain("japaneast", text + json);
        var content = File.ReadAllText(html);
        var report = XDocument.Parse(content);
        var css = Assert.Single(report.Descendants("style")).Value;
        Assert.Contains(".comparison thead", css);
        Assert.Contains(".comparison td:nth-child(2)::before", css);
        Assert.Contains(".comparison td:nth-child(3)::before", css);
        Assert.Empty(report.Descendants("script"));
        Assert.Contains("新たな不一致", content);
        Assert.Contains("TAG-001", content);
        Assert.DoesNotContain("HTTPS の必須化", content);
        string[] labels = ["--catalog", Sample("catalogs"), "--catalog-version", "2026.12"];
        Assert.Equal(json, Run(1, [.. args, "--format", "json", "--report", Local("labels.html"), .. labels]));
        Assert.Equal(text, Run(1, [.. args, "--report", Local("text.html"), .. labels]));
        var labeled = XDocument.Load(Local("labels.html"));
        string Section(string kind) => labeled.Descendants("section").Single(s => (string?)s.Attribute("id") == kind).Value;
        Assert.Contains("今回の設計", labeled.Root!.Value);
        Assert.Contains("HTTPS の必須化", Section("newFailure"));
        Assert.Contains("/properties/supportsHttpsTrafficOnly", Section("newFailure"));
        Assert.Contains("Blob の匿名アクセス", Section("continuingFailure"));
        Assert.Contains("TAG-001", Section("resolved"));
        Assert.Contains("network-monitor", Section("incomparable"));
        Assert.DoesNotContain("japaneast", content);
        Assert.Empty(Run(2, [.. args, "--report", html]));
        Assert.Equal(content, File.ReadAllText(html));
        Assert.Empty(Run(2, [.. args, "--before-bindings", "hidden-file"]));
    }

    [Fact]
    public void ReorderingChecksCannotChangeTheVerdict()
    {
        var yaml = Read("widgets.yaml");
        var snapshot = Read("offline/widgets.json");
        var pass = Record(yaml, snapshot);
        var fail = Record(yaml, snapshot.Replace("0,", "1,"));
        var old = JsonNode.Parse(fail)!;
        var checks = old["result"]!["checks"]!.AsArray();
        var last = checks[1];
        checks.RemoveAt(1);
        checks.Insert(0, last);
        var a = RecordedRun.Read(yaml, old.ToJsonString());
        var b = RecordedRun.Read(yaml, pass);
        Assert.Equal(new ChangeSummary(0, 0, 1, 1, 0), ResultComparison.Compare(a, b).Summary);
        Assert.Equal(new ChangeSummary(1, 0, 0, 1, 0), ResultComparison.Compare(b, a).Summary);
        Assert.Equal(ResultComparison.Compare(RecordedRun.Read(yaml, fail), b).Changes.ToArray(),
            ResultComparison.Compare(a, b).Changes.ToArray());
    }

    [Theory]
    [InlineData("widget-one", "widget-two")]
    [InlineData("rg-example", "another")]
    [InlineData("Example.Provider/widgets", "Example.Provider/tools")]
    [InlineData("2099-01-01", "2099-01-02")]
    [InlineData("environment: test", "environment: dev")]
    public void ReusingALogicalIdDoesNotProveIdentity(string find, string replace)
    {
        var yaml = Read("widgets.yaml");
        var snapshot = Read("offline/widgets.json");
        var result = ResultComparison.Compare(RunSnapshot(yaml, snapshot.Replace("0,", "1,")),
            RunSnapshot(yaml.Replace(find, replace), snapshot));
        Assert.All(result.Changes, c => Assert.Equal("targetChanged", c.Reason));
        Assert.Equal(0, result.Summary.Resolved);
    }

    [Fact]
    public void ChangingAnExpectationOrRemovingAPointerIsNotAResolution()
    {
        var yaml = Read("widgets.yaml");
        var current = yaml.Replace("capacity: 0", "capacity: 1").Replace("featureEnabled", "other");
        var snapshot = Read("offline/widgets.json").Replace("0,", "1,");
        var old = RunSnapshot(yaml, snapshot);
        var next = RunSnapshot(current, snapshot);
        var result = ResultComparison.Compare(old, next);
        Assert.Equal(new ChangeSummary(0, 0, 0, 0, 3), result.Summary);
        Assert.Contains(result.Changes, c => c.Reason == "definitionChanged");
        Assert.Contains(result.Changes, c => c.Reason == "noPreviousCheck");
        Assert.Contains(result.Changes, c => c.Reason == "noCurrentCheck");
    }

    [Fact]
    public void ArrayPositionsAreNotIdentitiesEvenWithKeyedMatching()
    {
        var yaml = Read("keyed-arrays.yaml");
        var snapshot = Read("offline/keyed-arrays.json");
        var old = RunSnapshot(Read("keyed-arrays-before.yaml"), snapshot.Replace("receive", "bad"));
        var result = ResultComparison.Compare(old, RunSnapshot(yaml, snapshot));
        Assert.Equal(6, result.Summary.Incomparable);
        Assert.All(result.Changes, c => Assert.Equal("array", c.Reason));
        Assert.DoesNotContain("east", JsonSerializer.Serialize(result));
    }

    [Fact]
    public void HtmlEncodesLabelsAndFailedRunsKeepExitTwo()
    {
        var yaml = Read("widgets.yaml").Replace("id: widget", "id: '<script>'");
        var snapshot = Read("offline/widgets.json").Replace("\"widget\"", "\"<script>\"");
        var report = Local("report.html");
        File.WriteAllText(Local("design.yaml"), yaml);
        File.WriteAllText(Local("a.json"), Record(yaml, snapshot));
        File.WriteAllText(Local("b.json"), Record(yaml, "{}"));
        var result = Parse(Run(2, "compare-results", Local("a.json"), Local("b.json"),
            "--design", Local("design.yaml"), "--format", "json", "--report", report));
        Assert.Contains(result.Changes, c => c.After?.Status == CheckStatus.ERROR);
        Assert.Equal(result.Changes.ToArray(), Parse(Run(2, "compare-results", Local("a.json"), Local("b.json"),
            "--design", Local("design.yaml"), "--format", "json", "--report", Local("errors.html"),
            "--catalog", Sample("catalogs"))).Changes.ToArray());
        Assert.DoesNotContain("容量", File.ReadAllText(Local("errors.html")));
        var html = File.ReadAllText(report);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Empty(XDocument.Parse(html).Descendants("script"));
    }

    [Fact]
    public void TutorialSeparatesCorrectingTheSnapshotFromChangingTheExpectation()
    {
        var tutorial = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "tutorial.md"));
        // Check the documented commands, but execute only the fixed arguments below in a private directory.
        string Step(int exit, params string[] args)
        {
            Assert.Contains("infraspeckit " + string.Join(' ', args), tutorial);
            return Run(exit, args.Select(arg => Path.GetExtension(arg) is ".yaml" or ".json" ? Local(arg) : arg).ToArray());
        }

        var original = Read("widgets.yaml");
        var snapshot = Read("offline/widgets.json");
        File.WriteAllText(Local("original.yaml"), original);
        File.WriteAllText(Local("revised.yaml"), original.Replace("capacity: 0", "capacity: 10"));
        File.WriteAllText(Local("fixed.json"), snapshot);
        File.WriteAllText(Local("observed.json"), snapshot.Replace("\"capacity\": 0", "\"capacity\": 10"));
        Step(0, "preflight", "original.yaml", "--snapshot", "observed.json", "--format", "json");
        Step(1, "test", "original.yaml", "--snapshot", "observed.json", "--evidence", "before.json");

        foreach (var (name, design, input, exit) in new[] {
            ("fixed", "original.yaml", "fixed.json", 0),
            ("revised", "revised.yaml", "observed.json", 1)
        })
        {
            string diff = $"{name}-diff.json";
            string evidence = $"{name}-test.json";
            Step(0, "diff", "original.yaml", design, "--evidence", diff);
            var changes = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Local(diff)))
                .GetProperty("design").GetProperty("changes");
            Step(0, "preflight", design, "--snapshot", input, "--format", "json");
            Step(0, "test", design, "--snapshot", input, "--evidence", evidence);
            string[] compare = ["compare-results", "before.json", evidence,
                "--previous-design", "original.yaml", "--design", design];
            var json = Step(exit, [.. compare, "--format", "json"]);
            Assert.Equal(json, Step(exit, [.. compare, "--before-snapshot", "observed.json",
                "--after-snapshot", input, "--format", "json"]));
            var result = Parse(json);
            var capacity = Assert.Single(result.Changes, c => c.Path == "/properties/capacity");
            if (name == "fixed")
            {
                Assert.Empty(changes.EnumerateArray());
                Assert.Equal("resolved", capacity.Kind);
                Assert.Equal(new ChangeSummary(0, 0, 1, 1, 0), result.Summary);
            }
            else
            {
                Assert.Equal(capacity.Path, Assert.Single(changes.EnumerateArray()).GetProperty("path").GetString());
                Assert.Equal("definitionChanged", capacity.Reason);
                Assert.Equal(new ChangeSummary(0, 0, 0, 1, 1), result.Summary);
            }
        }
        Assert.Empty(Step(2, "compare-results", "before.json", "revised-test.json",
            "--previous-design", "revised.yaml", "--design", "revised.yaml",
            "--before-snapshot", "observed.json", "--after-snapshot", "observed.json", "--format", "json"));
    }

    [Fact]
    public void PreviousErrorProducesAComparisonButDesignOnlyEvidenceDoesNot()
    {
        var design = Sample("widgets.yaml");
        var previous = Local("previous.json");
        var current = Local("current.json");
        var diff = Local("diff.json");
        File.WriteAllText(previous, Record(Read("widgets.yaml"), """{"resources":{}}"""));
        File.WriteAllText(current, Record(Read("widgets.yaml"), Read("offline/widgets.json")));
        Run(0, "diff", design, design, "--evidence", diff);

        string Compare(string first) => Run(2, "compare-results", first, current, "--design", design, "--format", "json");
        var comparison = Parse(Compare(previous));
        Assert.Equal(new ChangeSummary(0, 0, 0, 0, 3), comparison.Summary);
        var error = Assert.Single(comparison.Changes, c => c.Reason == "notEvaluated");
        Assert.Equal(new RecordedOutcome(CheckStatus.ERROR, "missingResource"), error.Before);
        Assert.Equal(2, comparison.Changes.Count(c => c.Reason == "noPreviousCheck"));
        Assert.Empty(Compare(diff));
    }

    [Fact]
    public void PreviousDesignIsCheckedAndInputFilesRemainUnchanged()
    {
        var yaml = Read("widgets.yaml");
        var old = yaml.Replace("capacity: 0", "capacity: 1");
        var snapshot = Read("offline/widgets.json");
        File.WriteAllText(Local("old.yaml"), old);
        var evidence = Record(old, snapshot);
        File.WriteAllText(Local("old.json"), evidence);
        File.WriteAllText(Local("new.json"), Record(yaml, snapshot));
        var result = Parse(Run(1, "compare-results", Local("old.json"), Local("new.json"),
            "--design", Sample("widgets.yaml"), "--previous-design", Local("old.yaml"), "--format", "json"));
        Assert.Equal(new ChangeSummary(0, 0, 0, 1, 1), result.Summary);
        Assert.Equal(evidence, File.ReadAllText(Local("old.json")));
    }

    [Fact]
    public void ChangedAssertionPathAndUnknownParentAreNotPaired()
    {
        var yaml = Read("storage.yaml");
        var snapshot = Read("offline/storage.json");
        var before = RunSnapshot(yaml, snapshot.Replace("Owner", "Different").Replace("properties", "other"));
        var after = RunSnapshot(yaml.Replace("$.tags.Owner", "$.tags.Different"), snapshot.Replace("Owner", "Different"));
        var result = ResultComparison.Compare(before, after);
        Assert.Equal(0, result.Summary.Resolved);
        Assert.Equal(2, result.Changes.Count(c => c.AssertionId == "ST-001" && c.Kind == "incomparable"));
        Assert.Contains(result.Changes, c => c.Path == "/properties" && c.Reason == "noCurrentCheck");
    }

    [Fact]
    public void HiddenChildrenAndCollisionsAreNeverPairedOrPrinted()
    {
        var yaml = Read("widgets.yaml").Replace("capacity: 0", "password: {hidden-child: 1, hidden-other: 2}");
        var snapshot = Read("offline/widgets.json").Replace("\"capacity\": 0", "\"password\": {\"hidden-child\": 1}");
        var run = RunSnapshot(yaml, snapshot);
        var result = ResultComparison.Compare(run, run);
        Assert.Equal(4, result.Changes.Count(c => c.Reason == "ambiguous"));
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(result));
        var single = RunSnapshot(yaml, Read("offline/widgets.json"));
        Assert.Contains(ResultComparison.Compare(single, single).Changes, c => c.Reason == "protected");
    }

    [Fact]
    public void AWholeRunErrorOrMissingResourceDoesNotClearFailures()
    {
        var yaml = Read("widgets.yaml");
        var failed = RunSnapshot(yaml, Read("offline/widgets.json").Replace("0,", "1,"));
        foreach (var data in new[] { "{}", """{"resources":{}}""", """{"resources":{},"skipped":["widget"]}""" })
        {
            var result = ResultComparison.Compare(failed, RunSnapshot(yaml, data));
            Assert.Equal(0, result.Summary.Resolved);
            Assert.Contains(result.Changes, c => c.Reason == "notEvaluated");
            Assert.Contains(result.Changes, c => c.Reason == "noCurrentCheck");
        }
    }

    [Fact]
    public void AzureRequiresBothValidatedBindingsWithoutConnecting()
    {
        var yaml = Read("storage.yaml");
        var snapshot = Read("offline/storage.json");
        var evidence = Record(yaml, snapshot);
        var azure = evidence.Replace("\"snapshot\"", "\"azure\"");
        File.WriteAllText(Local("a.json"), azure);
        File.WriteAllText(Local("b.json"), azure);
        var mapping = Sample("offline/storage.bindings.json");
        string[] args = ["compare-results", Local("a.json"), Local("b.json"), "--design", Sample("storage.yaml"), "--format", "json"];
        Assert.All(Parse(Run(1, args)).Changes, c => Assert.Equal("unverifiedBinding", c.Reason));
        var json = Run(0, [.. args, "--before-bindings", mapping, "--after-bindings", mapping]);
        Assert.Equal(8, Parse(json).Summary.UnchangedPasses);
        Assert.DoesNotContain("11111111", json);
        string[] labeled = [.. args, "--catalog", Sample("catalogs")];
        Assert.Equal(json, Run(0, [.. labeled, "--report", Local("same.html"), "--before-bindings", mapping, "--after-bindings", mapping]));
        var verified = File.ReadAllText(Local("same.html"));
        Assert.Contains("HTTPS の必須化", verified);
        Assert.DoesNotContain("11111111", verified);
        Assert.Equal(Run(1, args), Run(1, [.. labeled, "--report", Local("unknown.html")]));
        Assert.DoesNotContain("HTTPS の必須化", File.ReadAllText(Local("unknown.html")));
        var other = Local("binding.json");
        File.WriteAllText(other, File.ReadAllText(mapping).Replace("1111", "2222"));
        Run(1, [.. labeled, "--report", Local("changed.html"), "--before-bindings", mapping, "--after-bindings", other]);
        var changed = File.ReadAllText(Local("changed.html"));
        Assert.Contains("検査対象の変更", changed);
        Assert.DoesNotContain("HTTPS の必須化", changed);
        Assert.Equal(8, Parse(Run(1, [.. args, "--before-bindings", mapping, "--after-bindings", other])).Summary.Incomparable);
        File.WriteAllText(other, "{}");
        Assert.Empty(Run(2, [.. args, "--before-bindings", mapping, "--after-bindings", other]));
        File.WriteAllText(Local("b.json"), evidence);
        Assert.All(Parse(Run(1, args)).Changes, c => Assert.Equal("sourceChanged", c.Reason));
    }

    [Fact]
    public void InvalidEvidenceFailsClosedWithoutEchoingInput()
    {
        var yaml = Read("widgets.yaml");
        var json = Record(yaml, Read("offline/widgets.json"));
        File.WriteAllText(Local("valid.json"), json);
        var bad = Local("hidden-file.json");
        string[] args = ["compare-results", Local("valid.json"), bad, "--design", Sample("widgets.yaml"), "--format", "json"];
        Assert.Empty(Run(2, args));
        foreach (var invalid in new[]
        {
            "{", json.Insert(1, "\"source\":\"hidden-duplicate\","),
            json.Replace("\"pass\":2", "\"pass\":0"), json.Replace("\"PASS\"", "\"FAIL\""),
            json.Replace("\"match\"", "\"notFound\""), json.Replace("\"match\"", "\"hidden-reason\""),
            json.Replace("/properties/capacity", "/hidden-unknown"),
            json.Replace("\"PASS\"", "0"), json.Replace("widget", "hidden-resource")
        })
        {
            File.WriteAllText(bad, invalid);
            Assert.Empty(Run(2, args));
        }
        Run(0, "diff", Sample("widgets.yaml"), Sample("widgets.yaml"), "--evidence", Local("diff.json"));
        Assert.Empty(Run(2, "compare-results", Local("diff.json"), Local("valid.json"), "--design", Sample("widgets.yaml")));
    }
}
