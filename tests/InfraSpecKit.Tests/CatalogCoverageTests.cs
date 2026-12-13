using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class CatalogCoverageTests : IDisposable
{
    private static readonly JsonSchema Contract = JsonSchema.FromText(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalog-coverage.schema.json")));
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    public void Dispose() => directory.Delete(true);

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);
    private static string Starter => Sample("starter.yaml");
    private static string Labels => Sample("display-catalogs/starter.catalog.yaml");

    private string Input(string name, string yaml)
    {
        string file = Path.Combine(directory.FullName, name);
        File.WriteAllText(file, yaml);
        return file;
    }

    private static string Run(int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error, (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        Assert.Empty(error.ToString());
        Assert.Equal(expected, code);
        Assert.DoesNotContain("hidden-", output.ToString());
        return output.ToString();
    }

    private static CatalogCoverage Check(int exit, string design, string catalog, params string[] options)
    {
        string json = Run(exit, ["catalog", "coverage", design, "--catalog", catalog, "--format", "json", .. options]);
        var element = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(Contract.Evaluate(element).IsValid, json);
        var result = element.Deserialize<CatalogCoverage>(JsonSerializerOptions.Web)!;
        Assert.Equal(exit switch { 0 => "complete", 1 => "incomplete", _ => "error" }, result.Status);
        return result;
    }

    [Fact]
    public void CompleteDisplayDoesNotImplyApiCoverage()
    {
        string design = Sample("storage.yaml");
        string catalog = Sample("catalogs");
        var group = Assert.Single(Check(0, design, catalog).Groups);
        Assert.Equal("matched", group.Status);
        Assert.Equal(7, group.TotalPaths);
        Assert.Empty(group.MissingPaths);
        Assert.Contains("ISK406", Run(1, "validate", design, "--catalog", catalog, "--strict"));
        Assert.Contains("missing 0/7", Run(0, "catalog", "coverage", design, "--catalog", catalog));
    }

    [Fact]
    public void StrictlyValidApiWithOnlyAnEnglishLabelStillNeedsAReportName()
    {
        string spec = Sample("widgets-strict.yaml");
        string catalog = Input("catalog.yaml", File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"))
            .Replace("ja: 容量", ""));
        Run(0, "validate", spec, "--catalog", catalog, "--strict");
        var group = Assert.Single(Check(1, spec, catalog).Groups);
        Assert.Equal(["/properties/capacity"], group.MissingPaths);
    }

    [Fact]
    public void UneditedScaffoldAndPartialEditsRemainVisibleWithoutModifyingFiles()
    {
        string spec = Input("design.yaml", File.ReadAllText(Starter));
        string catalogs = Path.Combine(directory.FullName, "catalogs");
        Run(0, "catalog", "scaffold", spec, "--output", catalogs);
        string file = Assert.Single(Directory.GetFiles(catalogs));
        Assert.Equal(2, Check(1, spec, catalogs).Groups.Single().MissingPaths.Count);
        string edited = File.ReadAllText(file).Replace("ja: \"/properties/capacity\"", "ja: 容量");
        File.WriteAllText(file, edited);
        var group = Assert.Single(Check(1, spec, catalogs, "--catalog-version", "draft").Groups);
        Assert.Equal("draft", group.CatalogVersion);
        Assert.Equal(["/properties/publicAccess"], group.MissingPaths);
        string text = Run(1, "catalog", "coverage", spec, "--catalog", catalogs);
        Assert.Contains("/properties/publicAccess", text);
        Assert.DoesNotContain("/properties/capacity", text);
        Assert.Equal(edited, File.ReadAllText(file));
        Assert.Equal(File.ReadAllBytes(Starter), File.ReadAllBytes(spec));
        Assert.Single(Directory.GetFiles(catalogs));
    }

    [Fact]
    public void GroupsAcrossTargetsAndSortsDistinctPathsRegardlessOfResourceOrder()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml")).ReplaceLineEndings("\n");
        string catalog = Sample("display-catalogs");
        string[] resources = yaml.Split("\n  - id: storage-");
        string reversed = resources[0] + "\n  - id: storage-" + resources[2] + "\n  - id: storage-" + resources[1];
        var groups = Check(1, Sample("targets.yaml"), catalog).Groups;
        Assert.Equal(2, groups.Count);
        Assert.Equal("notFound", groups[0].Status);
        Assert.Equal("azure", groups[0].Provider);
        Assert.Null(groups[0].CatalogVersion);
        Assert.Equal(["/properties/capacity"], groups[0].MissingPaths);
        Assert.Equal("Microsoft.Storage/storageAccounts", groups[1].ResourceType);
        Assert.Equal(6, groups[1].TotalPaths);
        Assert.Equal(["/properties/allowBlobPublicAccess", "/properties/minimumTlsVersion",
            "/properties/publicNetworkAccess", "/properties/supportsHttpsTrafficOnly", "/sku/name"], groups[1].MissingPaths);
        var reordered = Check(1, Input("reordered.yaml", reversed), catalog);
        Assert.Equal(JsonSerializer.Serialize(groups), JsonSerializer.Serialize(reordered.Groups));
    }

    [Fact]
    public void ReportsDifferentApiVersionsSeparatelyWithoutFallingBack()
    {
        string spec = Input("design.yaml", File.ReadAllText(Starter).TrimEnd() + "\n" + """
              - id: another
                name: hidden-name
                target: demo
                type: Example.Provider/widgets
                apiVersion: "2099-01-02"
                expected: {properties: {capacity: hidden-value}}
            """);
        var groups = Check(1, spec, Labels).Groups;
        Assert.Equal(["matched", "apiVersionMismatch"], groups.Select(g => g.Status));
        Assert.Empty(groups[0].MissingPaths);
        Assert.Equal("2099-01-02", groups[1].ApiVersion);
        Assert.Null(groups[1].CatalogVersion);
        Assert.Equal(["/properties/capacity"], groups[1].MissingPaths);
    }

    [Fact]
    public void UsesEscapedReportPointersAndNeverReportsValuesOrProtectedChildren()
    {
        string spec = Input("design.yaml", File.ReadAllText(Sample("keyed-arrays.yaml"))
            .Replace("east", "hidden-east").Replace("west", "hidden-west").TrimEnd() + "\n" + """
                    'a/b~': [null, {}, [], ""]
                    password: {hidden-child: true}
                    internal: {hidden-custom: hidden-value}
                    pairs: [{name: apiKey, value: {hidden-nested: true}}]
            """);
        string catalog = Input("catalog.yaml", File.ReadAllText(Labels).TrimEnd() + "\n" + """
              - path: /properties/routes/0/capacity
                name: {ja: 容量}
            policy:
              - {path: /properties/internal, sensitive: true}
            """);
        var group = Assert.Single(Check(1, spec, catalog).Groups);
        Assert.Equal(14, group.TotalPaths);
        Assert.Equal(13, group.MissingPaths.Count);
        Assert.Contains("/properties/a~1b~0/3", group.MissingPaths);
        Assert.Contains("/properties/routes/0/name", group.MissingPaths);
        Assert.DoesNotContain("/properties/routes/0/capacity", group.MissingPaths);
        Assert.Contains("/properties/routes/1/capacity", group.MissingPaths);
        Assert.Contains("/properties/password", group.MissingPaths);
        Assert.Contains("/properties/internal", group.MissingPaths);
        Assert.Contains("/properties/pairs/0/value", group.MissingPaths);
        Run(1, "catalog", "coverage", spec, "--catalog", catalog);
    }

    [Theory]
    [InlineData("hidden-key: true", "ISK202")]
    [InlineData("type: token=hidden-type", "protectedIdentifier")]
    [InlineData("type: 'https://user:hidden-password@host/'", "protectedIdentifier")]
    public void DoesNotExposeUnsafeIdentifiersOrErrorDetails(string replacement, string expected)
    {
        string input = Input("private.yaml", File.ReadAllText(Starter).Replace("type: Example.Provider/widgets", replacement));
        var result = Check(2, input, Labels);
        Assert.Empty(result.Groups);
        Assert.Contains(expected, result.ErrorCodes);
        Assert.Contains(expected, Run(2, "catalog", "coverage", input, "--catalog", Labels));
    }

    [Fact]
    public void RejectsDuplicateBrokenAndAmbiguousCatalogsEvenWithOtherMatches()
    {
        string yaml = File.ReadAllText(Labels);
        Input("first.yaml", yaml);
        string root = directory.FullName;
        Input("second.yaml", yaml);
        Assert.Equal(["ISK303"], Check(2, Starter, root).ErrorCodes);
        Input("second.yaml", yaml.Replace("2026.12", "v2"));
        Assert.Equal(["ISK306"], Check(2, Starter, root).ErrorCodes);
        Assert.Equal(["ISK305"], Check(2, Starter, root, "--catalog-version", "absent").ErrorCodes);
        Check(0, Starter, root, "--catalog-version", "v2");
        Input("second.yaml", "display: [");
        Assert.Equal(["ISK101"], Check(2, Starter, root, "--catalog-version", "2026.12").ErrorCodes);
    }

    [Fact]
    public void InputErrorsCannotBeMistakenForMissingNames()
    {
        Assert.Equal(["ISK001"], Check(2, Starter, "https://example.invalid/").ErrorCodes);
        Assert.Equal(["ISK001"], Check(2, Sample("missing.yaml"), Labels).ErrorCodes);
        Assert.Equal(["ISK304"], Check(2, Starter, directory.FullName).ErrorCodes);
        Assert.Equal(["ISK405"], Check(2, Sample("invalid-policy.yaml"), Sample("catalogs")).ErrorCodes);
    }

    [Fact]
    public void ContractRejectsContradictoryResultsAndUnexpectedFields()
    {
        string json = Run(1, "catalog", "coverage", Sample("widgets.yaml"), "--catalog", Sample("catalogs"), "--format", "json");
        Assert.True(Contract.Evaluate(JsonSerializer.Deserialize<JsonElement>(json)).IsValid);
        foreach (var invalid in new[]
        {
            json.Replace("\"incomplete\"", "\"complete\""),
            json.Replace("\"incomplete\"", "\"error\""),
            json.Replace("\"errorCodes\":[]", "\"errorCodes\":[\"ISK001\"]"),
            json.Replace("\"totalPaths\":", "\"value\":0,\"totalPaths\":"),
            json.Replace("/properties/featureEnabled", "not-a-pointer")
        })
            Assert.False(Contract.Evaluate(JsonSerializer.Deserialize<JsonElement>(invalid)).IsValid);
    }

    [Fact]
    public void RequiresCatalogAndRejectsStrictAndUnknownFormats()
    {
        Assert.Contains("--catalog", Run(0, "catalog", "coverage", "--help"));
        foreach (string[] flags in new string[][] { [], ["--catalog", Labels, "--strict"], ["--catalog", Labels, "--format", "xml"] })
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            Assert.Equal(2, Program.Run(["catalog", "coverage", Starter, .. flags], output, error));
            Assert.Empty(output.ToString());
            Assert.Contains("Usage", error.ToString());
        }
    }
}
