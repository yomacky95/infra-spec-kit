using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class PreflightTests : IDisposable
{
    private static readonly JsonSchema Contract = JsonSchema.FromText(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "preflight.schema.json")));
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    public void Dispose() => directory.Delete(true);

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);
    private string FileName => Path.Combine(directory.FullName, "hidden-design.yaml");

    private string Write(string yaml)
    {
        File.WriteAllText(FileName, yaml);
        return FileName;
    }

    private static string Run(int exit, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        bool requested = false;
        int actual = Program.Run(args, output, error, (_, _) =>
        {
            requested = true;
            throw new InvalidOperationException();
        });
        Assert.False(requested);
        Assert.Empty(error.ToString());
        Assert.Equal(exit, actual);
        Assert.DoesNotContain("hidden-", output.ToString());
        return output.ToString();
    }

    private static PreflightResult Check(string file, int exit, int count, string? snapshot = null, bool incomplete = false)
    {
        string[] args = snapshot is null ? ["preflight", file] : ["preflight", file, "--snapshot", snapshot];
        string scope = snapshot is null ? "design" : "snapshot";
        string json = Run(exit, [.. args, "--format", "json"]);
        var element = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(Contract.Evaluate(element).IsValid, json);
        Assert.Equal(scope, element.GetProperty("scope").GetString());
        Assert.False(element.GetProperty("testExecuted").GetBoolean());
        var result = element.Deserialize<PreflightResult>(JsonSerializerOptions.Web)!;
        Assert.Equal(count, result.AssertionsChecked);
        Assert.Equal(exit switch { 0 => "ready", 1 => incomplete ? "incomplete" : "invalid", _ => "error" }, result.Status);
        string text = Run(exit, args);
        Assert.Contains($"Preflight ({scope}): {result.Status}", text);
        Assert.Contains("Test not run", text);
        Assert.DoesNotContain("PASS", text);
        foreach (var diagnostic in result.Diagnostics)
        {
            Assert.Contains(diagnostic.Code, text);
            if (diagnostic.Path is not null)
                Assert.Contains(diagnostic.Path, text);
        }
        return result;
    }

    [Theory]
    [InlineData("widgets.yaml", 0)]
    [InlineData("storage.yaml", 1)]
    [InlineData("targets.yaml", 1)]
    public void DesignAloneIsEnough(string sample, int count) =>
        Assert.Empty(Check(Sample(sample), 0, count).Diagnostics);

    [Fact]
    public void UnsupportedExpressionDoesNotChangeValidateOrTest()
    {
        string file = Write(File.ReadAllText(Sample("storage.yaml")).Replace("$.tags.Owner", "$..Owner"));
        Assert.Contains("\"valid\":true", Run(0, "validate", file, "--format", "json"));
        var diagnostic = Assert.Single(Check(file, 1, 1).Diagnostics);
        Assert.Equal("invalidOrUnsupportedPath", diagnostic.Code);
        Assert.Equal("/resources/0/assertions/0/path", diagnostic.Path);
        string test = Run(2, "test", file, "--snapshot", Sample("offline/storage.json"));
        Assert.Contains("ERROR storage-main [ST-001] invalidOrUnsupportedPath", test);
    }

    [Fact]
    public void OnlyGeneratedPositionsAreReportedInDesignOrder()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml")).Replace("storage-app", "hidden-resource")
            .Replace("$.tags.Owner", "$..hidden-field").Replace("TAG-001", "hidden-assertion").TrimEnd();
        string file = Write(yaml + """

                assertions:
                  - {id: A, path: "$['hidden-missing']", operator: exists}
                  - {id: B, path: "$.items[?@['hidden-filter']]", operator: exists}
                  - {id: C, path: "$['hidden-broken'", operator: exists}
            """);
        var result = Check(file, 1, 4);
        Assert.Equal(["/resources/0/assertions/0/path", "/resources/2/assertions/1/path",
            "/resources/2/assertions/2/path"], result.Diagnostics.Select(d => d.Path));
        Assert.All(result.Diagnostics, d => Assert.Equal("invalidOrUnsupportedPath", d.Code));
        Assert.Equal(result.Diagnostics, Check(file, 1, 4).Diagnostics);
    }

    [Theory]
    [InlineData("$", true)]
    [InlineData("$['a.b']", true)]
    [InlineData("$.items[0].name", true)]
    [InlineData("$.items[*].name", true)]
    [InlineData("$..name", false)]
    [InlineData("$.items[?@.name]", false)]
    [InlineData("$.items[1:3]", false)]
    [InlineData("$.items[0,1]", false)]
    [InlineData("$[", false)]
    public void UsesTheSameSelectorsAsComparison(string path, bool supported) =>
        CheckPath(path, supported);

    [Fact]
    public void LimitsAreInclusiveAndSharedWithTest()
    {
        string length = "$['" + new string('a', 1017) + "😀";
        CheckPath(length + "']", true);
        CheckPath(length + "b']", false);
        string depth = "$" + string.Concat(Enumerable.Repeat(".a", 64));
        CheckPath(depth, true);
        CheckPath(depth + ".b", false);
    }

    private static void CheckPath(string path, bool supported)
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")).TrimEnd() +
            "\n    assertions:\n      - {id: A, operator: exists, path: \"" + path + "\"}";
        var preflight = PreflightResult.Check(yaml);
        Assert.Equal(supported ? "ready" : "invalid", preflight.Status);
        var test = OfflineTest.Run(yaml, File.ReadAllText(Sample("offline/widgets.json")));
        var assertion = Assert.Single(test.Checks, c => c.AssertionId == "A");
        if (supported)
            Assert.Equal(path == "$" ? CheckStatus.PASS : CheckStatus.FAIL, assertion.Status);
        else
            Assert.Equal(assertion.Reason, Assert.Single(preflight.Diagnostics).Code);
    }

    [Theory]
    [InlineData("resources: [", "ISK101")]
    [InlineData("hidden-key: hidden-value\nhidden-key: 2", "ISK102")]
    [InlineData("hidden-unknown: hidden-value", "ISK202")]
    [InlineData("resources: hidden-value", "ISK203")]
    public void InvalidDesignReportsSourceCoordinatesOnly(string yaml, string code)
    {
        var result = Check(Write(yaml), 1, 0);
        Assert.Contains(result.Diagnostics, d => d.Code == code && d.Line > 0 && d.Column > 0);
        Assert.All(result.Diagnostics.Where(d => d.Code != "ISK201"), d => Assert.Null(d.Path));
    }

    [Fact]
    public void MissingFieldsAtTheSameLocationHaveDistinctSchemaPaths()
    {
        var result = Check(Write("version: \"1.0\""), 1, 0);
        Assert.Equal(["/metadata", "/resources", "/target"], result.Diagnostics.Select(d => d.Path));
    }

    [Fact]
    public void PreparationErrorsStopBeforeExpressions()
    {
        var yaml = File.ReadAllText(Sample("targets.yaml")).Replace("target: business", "target: hidden-unknown")
            .Replace("$.tags.Owner", "$..hidden-name");
        Assert.Equal("ISK502", Assert.Single(Check(Write(yaml), 1, 0).Diagnostics).Code);
    }

    [Fact]
    public void ReadFailuresAreDistinctFromInvalidDesigns()
    {
        Assert.Equal("ISK001", Assert.Single(Check(FileName, 2, 0).Diagnostics).Code);
        File.WriteAllBytes(FileName, [0xff]);
        Assert.Equal("ISK001", Assert.Single(Check(FileName, 2, 0).Diagnostics).Code);
        Assert.Equal("ISK001", Assert.Single(Check("https://hidden-host/design", 2, 0).Diagnostics).Code);
    }

    [Theory]
    [InlineData("--format", "hidden-format")]
    [InlineData("--azure", "hidden-file")]
    [InlineData("--catalog", "hidden-file")]
    public void InvalidArgumentsWriteOnlyUsage(string option, string value)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Program.Run(["preflight", Sample("widgets.yaml"), option, value], output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("preflight <file>", error.ToString());
        Assert.DoesNotContain("hidden-", error.ToString());
    }
}
