using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class OfflineTestTests
{
    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    private static void Conforms(string content, string name)
    {
        var schema = JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, $"{name}.schema.json")));
        Assert.True(schema.Evaluate(JsonSerializer.Deserialize<JsonElement>(content)).IsValid, content);
    }

    private static string Run(string design, string snapshot, int exit, bool json = true)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["test", design, "--snapshot", snapshot, "--format", json ? "json" : "text"], output, error);
        Assert.Empty(error.ToString());
        string result = output.ToString();
        Assert.DoesNotContain("hidden-", result);
        if (json)
            Conforms(result, "test-result");
        Assert.Equal(exit, code);
        return result;
    }

    [Theory]
    [InlineData("storage", "storage", 0, "PASS", 8, 0, 0)]
    [InlineData("widgets", "widgets", 0, "PASS", 2, 0, 0)]
    [InlineData("keyed-arrays", "keyed-arrays", 0, "PASS", 6, 0, 0)]
    [InlineData("targets", "targets-drift", 1, "FAIL", 6, 2, 1)]
    public void FixturesProduceRepeatableResults(string design, string snapshot, int exit, string status, int pass, int fail, int skip)
    {
        string yaml = Sample($"{design}.yaml");
        string json = Sample($"offline/{snapshot}.json");
        Conforms(File.ReadAllText(json), "snapshot");
        string result = Run(yaml, json, exit);
        Assert.Equal(result, Run(yaml, json, exit));
        var report = JsonSerializer.Deserialize<JsonElement>(result);
        Assert.Equal(status, report.GetProperty("status").GetString());
        var counts = report.GetProperty("summary");
        Assert.Equal(pass, counts.GetProperty("pass").GetInt32());
        Assert.Equal(fail, counts.GetProperty("fail").GetInt32());
        Assert.Equal(skip, counts.GetProperty("skip").GetInt32());
        Assert.Equal(pass + fail + skip, report.GetProperty("checks").GetArrayLength());
        string text = Run(yaml, json, exit, false);
        Assert.Contains($"Result {status} | PASS {pass} FAIL {fail} ERROR 0 SKIP {skip}", text);
        if (fail > 0)
        {
            Assert.Contains("FAIL storage-app /properties/allowBlobPublicAccess valueMismatch", text);
            Assert.Contains("FAIL storage-app [TAG-001] $.tags.Owner notFound", text);
            Assert.Contains("SKIP network-monitor", text);
        }
    }

    private const string Design = """
        version: "1.0"
        metadata: {project: Example, environment: test}
        target: {provider: azure, subscriptionId: hidden-sub, resourceGroup: sample}
        resources:
          - id: entry
            name: example
            type: Fictional/unregistered
            apiVersion: v1
            expected: {value: null}
        """;

    private static ComparisonResult Check(string yaml, string actual) =>
        OfflineTest.Run(yaml, "{\"resources\":{\"entry\":" + actual + "}}");

    [Theory]
    [InlineData("null", "{}", "missingProperty")]
    [InlineData("null", "{\"value\":null}", "match")]
    [InlineData("false", "{\"value\":0}", "typeMismatch")]
    [InlineData("false", "{\"value\":true}", "valueMismatch")]
    [InlineData("0", "{\"value\":\"0\"}", "typeMismatch")]
    [InlineData("0", "{\"value\":false}", "typeMismatch")]
    [InlineData("0.10", "{\"value\":1e-1}", "match")]
    [InlineData("9007199254740993", "{\"value\":9007199254740992}", "valueMismatch")]
    [InlineData("''", "{\"value\":\"\"}", "match")]
    [InlineData("''", "{\"value\":null}", "typeMismatch")]
    [InlineData("Sample", "{\"value\":\"sample\"}", "valueMismatch")]
    [InlineData("[]", "{\"value\":[]}", "match")]
    [InlineData("[]", "{\"value\":[0]}", "lengthMismatch")]
    [InlineData("[0]", "{\"value\":[]}", "lengthMismatch")]
    [InlineData("{}", "{\"value\":{\"unused\":true}}", "match")]
    [InlineData("{}", "{\"value\":[]}", "typeMismatch")]
    [InlineData("{inner: 1}", "{\"value\":null}", "typeMismatch")]
    [InlineData("null", "{\"Value\":null}", "missingProperty")]
    public void ValuesAreTypedAndOnlyDeclaredPropertiesCount(string value, string actual, string reason)
    {
        var report = Check(Design.Replace("value: null", $"value: {value}"), actual);
        var item = Assert.Single(report.Checks);
        Assert.Equal("/value", item.Path);
        Assert.Equal(reason, item.Reason);
        Assert.Equal(reason == "match" ? CheckStatus.PASS : CheckStatus.FAIL, report.Status);
    }

    [Fact]
    public void ObjectKeyOrderIsIrrelevantButArrayOrderAndLengthMatter()
    {
        var result = Check(Design.Replace("value: null", "'a/b~c': [{x: 1, y: 2}, 3, 4]"),
            """{"a/b~c":[{"y":2,"ignored":true,"x":1},4,3,5]}""");
        Assert.Equal(new CheckSummary(2, 3, 0, 0), result.Summary);
        Assert.Equal(["/a~1b~0c", "/a~1b~0c/0/x", "/a~1b~0c/0/y", "/a~1b~0c/1", "/a~1b~0c/2"],
            result.Checks.Select(c => c.Path));
    }

    [Theory]
    [InlineData("$", CheckStatus.PASS)]
    [InlineData("$.value", CheckStatus.PASS)]
    [InlineData("$.items[0].key", CheckStatus.PASS)]
    [InlineData("$.items[*].key", CheckStatus.PASS)]
    [InlineData("$['a.b']", CheckStatus.PASS)]
    [InlineData("$.items[1].key", CheckStatus.FAIL)]
    [InlineData("$.missing", CheckStatus.FAIL)]
    [InlineData("$[", CheckStatus.ERROR)]
    [InlineData("$.items[", CheckStatus.ERROR)]
    [InlineData("$..key", CheckStatus.ERROR)]
    [InlineData("$.items[?@.key]", CheckStatus.ERROR)]
    [InlineData("$.items[0,1]", CheckStatus.ERROR)]
    public void ExistsSelectsNodesIncludingNullAndNeverPassesInvalidPaths(string path, CheckStatus status)
    {
        string yaml = Design + "\n    assertions:\n      - {id: A1, operator: exists, path: \"" + path + "\"}";
        var result = Check(yaml, """{"value":null,"items":[{"key":false}],"a.b":0}""");
        Assert.Equal(status, result.Status);
        Assert.Equal("A1", result.Checks[1].AssertionId);
        Assert.Equal(status, result.Checks[1].Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"resources":{"entry":{"value":null,"value":0}}}""")]
    [InlineData("""{"resources":{"entry":{"value":null,"val\u0075e":null}}}""")]
    [InlineData("""{"resources":{"entry":{"value":null,"unused":"\ud800"}}}""")]
    [InlineData("""{"resources":{"entry":null}}""")]
    [InlineData("""{"resources":{"entry":[]}}""")]
    [InlineData("""{"resources":{"entry":{}, "other":{}}}""")]
    [InlineData("""{"resources":{"entry":{}}, "skipped":["entry"]}""")]
    [InlineData("""{"resources":{}, "skipped":["entry","entry"]}""")]
    [InlineData("""{"resources":{}, "skipped":["other"]}""")]
    [InlineData("""{"resources":{}, "skipped":"entry"}""")]
    [InlineData("""{"resources":{}, "other":true}""")]
    [InlineData("""{"resources":{"entry":{"value":null}},}""")]
    public void InvalidSnapshotsAreErrors(string snapshot) =>
        Assert.Equal(CheckStatus.ERROR, OfflineTest.Run(Design, snapshot).Status);

    [Fact]
    public void SecretSubtreesAreComparedWithoutPrintingNestedKeys()
    {
        var result = Check(Design.Replace("value: null", "secrets: [{hidden-id: hidden-value}]"),
            """{"secrets":[{"hidden-id":"hidden-other"}]}""");
        Assert.Equal(CheckStatus.FAIL, result.Status);
        Assert.Equal("/secrets", Assert.Single(result.Checks).Path);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(result));
    }

    [Fact]
    public void MissingDataIsAnErrorEvenAlongsideFailureOrExclusion()
    {
        var result = OfflineTest.Run(File.ReadAllText(Sample("targets.yaml")),
            """{"resources":{"storage-app":{}},"skipped":["network-monitor"]}""");
        Assert.Equal(CheckStatus.ERROR, result.Status);
        Assert.True(result.Summary.Fail > 0);
        Assert.Equal(1, result.Summary.Skip);
        var error = Assert.Single(result.Checks, c => c.Status == CheckStatus.ERROR);
        Assert.Equal("storage-logs", error.ResourceId);
        Assert.Equal("missingResource", error.Reason);
    }

    [Fact]
    public void CliNeverEchoesValuesAndDoesNotSucceedForSkippedOrBrokenInputs()
    {
        string dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string yaml = Path.Combine(dir, "design.yaml");
            string data = Path.Combine(dir, "hidden-file.json");
            File.WriteAllText(yaml, Design.Replace("value: null", "password: hidden-expected, other: hidden-other"));
            File.WriteAllText(data, """{"resources":{"entry":{"password":"hidden-actual","other":"hidden-other"}}}""");
            Assert.Contains("valueMismatch", Run(yaml, data, 1));
            Assert.Contains("valueMismatch", Run(yaml, data, 1, false));
            File.WriteAllText(data, """{"resources":{},"skipped":["entry"]}""");
            Assert.Contains("SKIP", Run(yaml, data, 1));
            File.WriteAllText(data, "hidden-broken");
            Assert.Contains("invalidSnapshot", Run(yaml, data, 2));
            Assert.Contains("invalidDesign", Run(Sample("invalid.yaml"), data, 2));
            File.WriteAllBytes(data, [0xff, 0xfe]);
            Assert.Contains("inputReadFailed", Run(yaml, data, 2));
            Assert.Contains("inputReadFailed", Run(yaml, "https://hidden-example.invalid/", 2));
            Assert.Contains("inputReadFailed", Run(yaml, Path.Combine(dir, "missing.json"), 2));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void SnapshotIsRequiredAndFormatsAreRestricted()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Program.Run(["test", "design.yaml"], output, error));
        Assert.Equal(2, Program.Run(["test", "design.yaml", "--snapshot", "test.json", "--format", "html"], output, error));
        Assert.Empty(output.ToString());
    }
}
