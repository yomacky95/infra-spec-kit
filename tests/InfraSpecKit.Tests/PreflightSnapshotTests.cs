using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class PreflightTests
{
    private string Snapshot(string json)
    {
        string file = Path.Combine(directory.FullName, "hidden-snapshot.json");
        File.WriteAllText(file, json);
        return file;
    }

    [Theory]
    [InlineData("widgets", 0)]
    [InlineData("storage", 1)]
    [InlineData("keyed-arrays", 0)]
    public void CompleteSnapshotIsReady(string sample, int count) =>
        Assert.Empty(Check(Sample($"{sample}.yaml"), 0, count, Sample($"offline/{sample}.json")).Diagnostics);

    [Fact]
    public void PreflightIgnoresValueDifferencesAndDoesNotEvaluateAssertions()
    {
        string design = Sample("widgets.yaml");
        string snapshot = Snapshot(File.ReadAllText(Sample("offline/widgets.json")).Replace("\"capacity\": 0", "\"capacity\": 42"));
        Assert.Empty(Check(design, 0, 0, snapshot).Diagnostics);
        Assert.Contains("valueMismatch", Run(1, "test", design, "--snapshot", snapshot));

        string storage = Sample("storage.yaml");
        string empty = Snapshot("""{"resources":{"storage-main":{}}}""");
        Assert.Empty(Check(storage, 0, 1, empty).Diagnostics);
        Assert.Contains("notFound", Run(1, "test", storage, "--snapshot", empty));
    }

    [Fact]
    public void ExplicitExclusionsDoNotImplyMalformedInput()
    {
        string design = Sample("targets.yaml");
        var result = Check(design, 1, 1, Sample("offline/targets-drift.json"), incomplete: true);
        Assert.Equal(new PreflightDiagnostic("excluded", "/resources/2"), Assert.Single(result.Diagnostics));

        string all = Snapshot("""{"resources":{},"skipped":["network-monitor","storage-logs","storage-app"]}""");
        var excluded = Check(design, 1, 1, all, incomplete: true).Diagnostics;
        Assert.Equal(["/resources/0", "/resources/1", "/resources/2"], excluded.Select(d => d.Path));
        Assert.All(excluded, d => Assert.Equal("excluded", d.Code));
        Assert.Contains("SKIP 3", Run(1, "test", design, "--snapshot", all));
    }

    [Fact]
    public void MissingInvalidAndExcludedStayInDesignOrderForBothCommands()
    {
        string design = Sample("targets.yaml");
        string snapshot = Snapshot("""{"resources":{"storage-logs":null},"skipped":["network-monitor"]}""");
        var diagnostics = Check(design, 1, 1, snapshot).Diagnostics;
        Assert.Equal(["missingResource", "invalidResource", "excluded"], diagnostics.Select(d => d.Code));
        Assert.Equal(["/resources/0", "/resources/1", "/resources/2"], diagnostics.Select(d => d.Path));
        var test = OfflineTest.Run(File.ReadAllText(design), File.ReadAllText(snapshot));
        Assert.Equal(["storage-app", "storage-logs", "network-monitor"], test.Checks.Select(c => c.ResourceId));
        Assert.Equal(diagnostics.Select(d => d.Code), test.Checks.Select(c => c.Reason));
        Assert.Equal([CheckStatus.ERROR, CheckStatus.ERROR, CheckStatus.SKIP], test.Checks.Select(c => c.Status));
    }

    [Fact]
    public void WrongSnapshotIdentifiesOnlyDesignPositions()
    {
        string design = Sample("widgets.yaml");
        string other = Sample("offline/storage.json");
        var result = Check(design, 1, 0, other);
        Assert.Equal(["unexpectedResource", "missingResource"], result.Diagnostics.Select(d => d.Code));
        Assert.Null(result.Diagnostics[0].Path);
        Assert.Equal("/resources/0", result.Diagnostics[1].Path);
        Assert.Contains("invalidSnapshot", Run(2, "test", design, "--snapshot", other));
    }

    [Theory]
    [InlineData("", "invalidJson")]
    [InlineData("hidden-broken", "invalidJson")]
    [InlineData("""{"resources":{},}""", "invalidJson")]
    [InlineData("""{"resources":{"widget":{"extra":"\ud800"}}}""", "invalidJson")]
    [InlineData("""{"resources":{},"resources":{}}""", "duplicateKey")]
    [InlineData("""{"resources":{"widget":{},"wid\u0067et":{}}}""", "duplicateKey")]
    [InlineData("""{"resources":{"widget":{"hidden-key":1,"hidden-key":2}}}""", "duplicateKey")]
    [InlineData("""{"resources":{},"resources":{},}""", "invalidJson")]
    [InlineData("null", "invalidSnapshot")]
    [InlineData("{}", "invalidSnapshot")]
    [InlineData("""{"resources":[]}""", "invalidSnapshot")]
    [InlineData("""{"resources":{},"hidden-key":"hidden-value"}""", "invalidSnapshot")]
    [InlineData("""{"resources":{"widget":{},"hidden-other":{"password":"hidden-value"}}}""", "unexpectedResource")]
    [InlineData("""{"resources":{"widget":{}},"skipped":{}}""", "invalidSkipped")]
    [InlineData("""{"resources":{"widget":{}},"skipped":[false]}""", "invalidSkipped")]
    [InlineData("""{"resources":{"widget":{}},"skipped":["hidden-unknown"]}""", "unknownSkipped")]
    [InlineData("""{"resources":{"widget":{}},"skipped":["widget"]}""", "conflictingSkipped", "/resources/0")]
    [InlineData("""{"resources":{},"skipped":["widget","widget"]}""", "duplicateSkipped", "/resources/0")]
    public void BrokenSnapshotsAreDiagnosedWithoutEchoingInput(string json, string code, string? path = null)
    {
        string design = Sample("widgets.yaml");
        var result = Check(design, 1, 0, Snapshot(json));
        Assert.Equal(new PreflightDiagnostic(code, path), Assert.Single(result.Diagnostics));
        var test = OfflineTest.Run(File.ReadAllText(design), json);
        Assert.Equal("invalidSnapshot", Assert.Single(test.Checks).Reason);
    }

    [Fact]
    public void MappingIsCaseSensitiveAndUnknownKeysStayHidden()
    {
        var design = Write(File.ReadAllText(Sample("widgets.yaml")).Replace("id: widget", "id: hidden-widget"));
        string json = """
            {"resources":{"hidden-Widget":{"hidden-name":"hidden-value"}},
             "skipped":["hidden-unknown","hidden-unknown"]}
            """;
        var diagnostics = Check(design, 1, 0, Snapshot(json)).Diagnostics;
        Assert.Equal(["unexpectedResource", "unknownSkipped", "duplicateSkipped", "missingResource"],
            diagnostics.Select(d => d.Code));
        Assert.All(diagnostics.Take(3), d => Assert.Null(d.Path));
    }

    [Fact]
    public void DesignDiagnosticsPrecedeMappingProblems()
    {
        var file = Write(File.ReadAllText(Sample("storage.yaml")).Replace("$.tags.Owner", "$..hidden-key"));
        var result = Check(file, 1, 1, Snapshot("""{"resources":{}}"""));
        Assert.Equal(["invalidOrUnsupportedPath", "missingResource"], result.Diagnostics.Select(d => d.Code));
        var broken = Check(Write("resources: ["), 1, 0, Snapshot("hidden-broken"));
        Assert.Equal("ISK101", Assert.Single(broken.Diagnostics).Code);
    }

    [Fact]
    public void ExclusionCannotHideInvalidAssertions()
    {
        string design = Write(File.ReadAllText(Sample("storage.yaml")).Replace("$.tags.Owner", "$..hidden-key"));
        string snapshot = Snapshot("""{"resources":{},"skipped":["storage-main"]}""");
        var result = Check(design, 1, 1, snapshot);
        Assert.Equal(["invalidOrUnsupportedPath", "excluded"], result.Diagnostics.Select(d => d.Code));
        Assert.Contains("SKIP storage-main", Run(1, "test", design, "--snapshot", snapshot));
    }

    [Fact]
    public void UnreadableSnapshotIsAnExecutionError()
    {
        string design = Sample("widgets.yaml");
        Assert.Equal("ISK001", Assert.Single(Check(design, 2, 0, FileName).Diagnostics).Code);
        File.WriteAllBytes(FileName, [0xff]);
        Assert.Equal("ISK001", Assert.Single(Check(design, 2, 0, FileName).Diagnostics).Code);
    }

    [Fact]
    public void SnapshotCannotBeCombinedWithAzure()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Program.Run(["preflight", Sample("widgets.yaml"), "--snapshot", "hidden-file",
            "--azure", "hidden-azure"], output, error));
        Assert.Empty(output.ToString());
        Assert.DoesNotContain("hidden-", error.ToString());
    }

    [Fact]
    public void ContractRequiresSnapshotScopeAndSafeDesignReferences()
    {
        string json = Run(1, "preflight", Sample("widgets.yaml"), "--snapshot", Snapshot("""{"resources":{}}"""),
            "--format", "json");
        Assert.True(Contract.Evaluate(JsonSerializer.Deserialize<JsonElement>(json)).IsValid);
        Assert.False(Contract.Evaluate(JsonSerializer.Deserialize<JsonElement>(json.Replace("snapshot", "design"))).IsValid);
        Assert.False(Contract.Evaluate(JsonSerializer.Deserialize<JsonElement>(json.Replace("/resources/0", "/hidden-id"))).IsValid);
    }
}
