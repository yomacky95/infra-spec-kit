using System.Text.Json;
using InfraSpecKit.Cli;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class CatalogPlanTests : IDisposable
{
    private static readonly JsonSchema Contract = TestSchemas.Load("catalog-plan");
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    public void Dispose() => directory.Delete(true);

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    private string Input(string name, string yaml)
    {
        string path = Path.Combine(directory.FullName, name);
        File.WriteAllText(path, yaml);
        return path;
    }

    private static string Run(int exit, params string[] args) => Invoke(exit, exit == 2, args);

    private static string Invoke(int exit, bool diagnostic, string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["catalog", "plan", .. args], output, error,
            (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        Assert.Equal(exit, code);
        Assert.DoesNotContain("hidden-", output.ToString());
        Assert.DoesNotContain("hidden-", error.ToString());
        Assert.Empty((diagnostic ? output : error).ToString());
        return (diagnostic ? error : output).ToString().ReplaceLineEndings("\n").TrimEnd();
    }

    private static JsonElement Plan(int exit, string design, string catalog, params string[] options)
    {
        string json = Invoke(exit, false, [design, "--catalog", catalog, "--format", "json", .. options]);
        var result = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(Contract.Evaluate(result).IsValid, json);
        Assert.Equal(exit switch { 0 => "complete", 1 => "incomplete", _ => "error" }, result.GetProperty("status").GetString());
        return result;
    }

    private static string[] Actions(JsonElement group) => group.GetProperty("edits").EnumerateArray()
        .Select(e => $"{e.GetProperty("kind")} {e.GetProperty("path")}").ToArray();

    [Fact]
    public void ListsOnlyMissingEntriesAndLeavesInputsUntouched()
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")).Replace("featureEnabled: false",
            "featureEnabled: false\n        retryCount: 3");
        string design = Input("hidden-design.yaml", yaml);
        string source = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"));
        string catalog = Input("hidden-catalog.yaml", source);
        var group = Plan(1, design, catalog).GetProperty("groups")[0];
        Assert.Equal(["add /properties/featureEnabled", "add /properties/retryCount"], Actions(group));
        Assert.Equal(Run(1, design, "--catalog", catalog), Run(1, design, "--catalog", catalog, "--format", "text"));
        Assert.Equal("""
            azure | Example.Provider/widgets | API 2099-01-01 | catalog 2026.12
              ADD     /properties/featureEnabled
              ADD     /properties/retryCount
            """.ReplaceLineEndings("\n"), Run(1, design, "--catalog", catalog));
        Assert.Equal(yaml, File.ReadAllText(design));
        Assert.Equal(source, File.ReadAllText(catalog));
        Assert.Equal(2, directory.GetFileSystemInfos().Length);
    }

    [Fact]
    public void DistinguishesExistingEntriesAndProtectedFieldsWithoutEchoingInput()
    {
        string yaml = File.ReadAllText(Sample("starter.yaml"))
            .Replace("id: orders", "id: hidden-resource")
            .Replace("accountId: example", "accountId: hidden-account")
            .Replace("capacity: 10", "capacity: hidden-value").TrimEnd() + "\n" + """
                    credentials: {hidden-child: hidden-secret}
                    internal: {hidden-private: hidden-custom}
                    extra: hidden-setting
            """;
        string catalog = File.ReadAllText(Sample("display-catalogs/starter.catalog.yaml"))
            .Replace("ja: 同時に受け付ける注文数", "en: hidden-english")
            .Replace("ja: 外部からのアクセス", "ja: /properties/publicAccess")
            .Replace("注文受付", "hidden-label").TrimEnd() + "\n" + """
              - path: /properties/extra
                name: {ja: 'token=hidden-secret'}
            policy:
              - {path: /properties/internal, sensitive: true}
            """;
        string design = Input("hidden-design.yaml", yaml);
        string labels = Input("hidden-labels.yaml", catalog);
        Assert.Equal("""
            example | Example.Provider/widgets | API 2099-01-01 | catalog 2026.12
              UPDATE  /properties/capacity
              REVIEW  /properties/credentials
              REVIEW  /properties/extra
              REVIEW  /properties/internal
              UPDATE  /properties/publicAccess
            """.ReplaceLineEndings("\n"), Run(1, design, "--catalog", labels, "--catalog-version", "2026.12"));
        Assert.Contains("ISK305", Run(2, design, "--catalog", labels, "--catalog-version", "hidden-absent"));
        var group = Plan(1, design, labels, "--catalog-version", "2026.12").GetProperty("groups")[0];
        Assert.Equal("2026.12", group.GetProperty("catalogVersion").GetString());
        Assert.Equal(["update /properties/capacity", "review /properties/credentials", "review /properties/extra",
            "review /properties/internal", "update /properties/publicAccess"], Actions(group));
        Assert.Equal("ISK305", Plan(2, design, labels, "--catalog-version", "hidden-absent").GetProperty("errorCodes")[0].GetString());
    }

    [Fact]
    public void CompleteCatalogNeedsNoEditsEvenWithUnregisteredApiPaths()
    {
        string result = Run(0, Sample("targets.yaml"), "--catalog", Sample("catalogs"));
        Assert.Equal("""
            azure | Example.Provider/widgets | API 2099-01-01 | catalog 2026.12
              No edits needed.
            azure | Microsoft.Storage/storageAccounts | API 2025-08-01 | catalog 2026.12
              No edits needed.
            """.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void ReportsUnmatchedGroupsWithoutRecommendingEditsOrUsingAnotherVersion()
    {
        string source = File.ReadAllText(Sample("catalogs/storage.catalog.yaml"))
            .Replace("2025-08-01", "2025-08-02");
        var catalog = Input("storage.yaml", source);
        var groups = Plan(1, Sample("targets.yaml"), catalog).GetProperty("groups");
        Assert.Equal("notFound", groups[0].GetProperty("status").GetString());
        Assert.Equal("apiVersionMismatch", groups[1].GetProperty("status").GetString());
        Assert.All(groups.EnumerateArray(), g =>
        {
            Assert.Equal(JsonValueKind.Null, g.GetProperty("catalogVersion").ValueKind);
            Assert.Empty(Actions(g));
        });
        string result = Run(1, Sample("targets.yaml"), "--catalog", catalog);
        Assert.Equal("""
            azure | Example.Provider/widgets | API 2099-01-01 | No matching catalog (type not registered)
            azure | Microsoft.Storage/storageAccounts | API 2025-08-01 | No matching catalog (API version mismatch)
            """.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void SharedPathsAreListedOnceAndNeverAppliedAcrossApiVersions()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml")).ReplaceLineEndings("\n")
            .Replace("location: japaneast", "location: japaneast\n      internal: {hidden-child: hidden-value}")
            .TrimEnd() + "\n" + """
              - id: hidden-another
                target: audit
                name: hidden-name
                type: Microsoft.Storage/storageAccounts
                apiVersion: "2099-01-01"
                expected: {location: hidden-setting}
            """;
        string source = File.ReadAllText(Sample("display-catalogs/storage.catalog.yaml"))
            .Replace("ja: 配置リージョン", "en: hidden-label").TrimEnd() + "\n" + """
            policy:
              - {path: /internal, sensitive: true}
            """;
        string design = Input("targets.yaml", yaml);
        string catalog = Input("catalog.yaml", source);
        string result = Run(1, design, "--catalog", catalog);
        Assert.Contains("Example.Provider/widgets | API 2099-01-01 | No matching catalog (type not registered)", result);
        Assert.EndsWith("Microsoft.Storage/storageAccounts | API 2099-01-01 | No matching catalog (API version mismatch)", result);
        Assert.Single(result.Split('\n'), line => line == "  UPDATE  /location");
        Assert.Single(result.Split('\n'), line => line == "  REVIEW  /internal");
        Assert.Equal(result, Run(1, design, "--catalog", catalog));
        Assert.Equal(yaml, File.ReadAllText(design));
        Assert.Equal(source, File.ReadAllText(catalog));
        Assert.Equal(2, directory.GetFileSystemInfos().Length);
    }

    [Fact]
    public void NeverPrintsPartialPlansOrPrivateDiagnostics()
    {
        var catalog = Sample("display-catalogs");
        string yaml = File.ReadAllText(Sample("targets.yaml")).Replace("Microsoft.Storage/storageAccounts", "token=hidden-type");
        string design = Input("hidden-design.yaml", yaml);
        Assert.Contains("protectedIdentifier", Run(2, design, "--catalog", catalog));
        Assert.Contains("ISK001", Run(2, design, "--catalog", "https://hidden-host/catalog.yaml"));
        Assert.Contains("ISK001", Run(2, Sample("hidden-absent.yaml"), "--catalog", catalog));
        var broken = Input("hidden-bad.yaml", "hidden-key: [");
        Assert.Contains("ISK101", Run(2, Sample("targets.yaml"), "--catalog", broken));
        Assert.Equal("ISK101", Plan(2, Sample("targets.yaml"), broken).GetProperty("errorCodes")[0].GetString());
        Assert.Equal("protectedIdentifier", Plan(2, design, catalog).GetProperty("errorCodes")[0].GetString());
        Assert.Equal("ISK001", Plan(2, Sample("hidden-absent.yaml"), catalog).GetProperty("errorCodes")[0].GetString());
    }

    [Theory]
    [InlineData("storage.yaml", "catalogs")]
    [InlineData("widgets-retry.yaml", "reviewed-catalogs")]
    public void CompleteJsonDoesNotSuggestEdits(string file, string catalog)
    {
        var group = Plan(0, Sample(file), Sample(catalog)).GetProperty("groups")[0];
        Assert.Equal("matched", group.GetProperty("status").GetString());
        Assert.Empty(Actions(group));
    }

    [Fact]
    public void TutorialKeepsTheSameGapUntilAReviewerSuppliesTheLabel()
    {
        string tutorial = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tutorial.md")).ReplaceLineEndings("\n");
        const string command = "infraspeckit catalog plan samples/widgets.yaml --catalog samples/catalogs/widgets.catalog.yaml --format json";
        Assert.Contains(command, tutorial);
        string section = tutorial.Split(command, 2)[1].Split("\n## ", 2)[0];
        string[] blocks = section.Split("```yaml\n");
        Assert.Equal(3, blocks.Length);
        string entry = blocks[1].Split("\n```", 2)[0];
        string policy = blocks[2].Split("\n```", 2)[0];
        string original = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml")).ReplaceLineEndings("\n").TrimEnd();
        string draft = original.Replace("\npolicy:", $"\n{entry}\npolicy:");
        string protectedDraft = draft + "\n" + policy;
        string design = Sample("widgets.yaml");
        foreach (var (yaml, kind) in new[] { (original, "add"), (draft, "update"), (protectedDraft, "review") })
        {
            var group = Plan(1, design, Input(kind + ".yaml", yaml)).GetProperty("groups")[0];
            Assert.Equal([kind + " /properties/featureEnabled"], Actions(group));
        }
        var reviewed = protectedDraft.Replace("{en: Feature}", "{en: Feature, ja: 機能の有効化}");
        Assert.Empty(Actions(Plan(0, design, Input("reviewed.yaml", reviewed)).GetProperty("groups")[0]));
    }

    [Fact]
    public void AmbiguousCatalogHasNoPartialResults()
    {
        string source = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"));
        Input("one.yaml", source);
        Input("two.yaml", source.Replace("2026.12", "draft"));
        var result = Plan(2, Sample("targets.yaml"), directory.FullName);
        Assert.Empty(result.GetProperty("groups").EnumerateArray());
        Assert.Equal("ISK306", result.GetProperty("errorCodes")[0].GetString());
    }

    [Fact]
    public void ProtectedOccurrenceWinsAcrossTargetsRegardlessOfOrder()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml")).ReplaceLineEndings("\n")
            .Replace("location: japaneast\n      sku:", "location: 'token=hidden-value'\n      sku:");
        string[] parts = yaml.Split("\n  - id: storage-");
        string reversed = parts[0] + "\n  - id: storage-" + parts[2] + "\n  - id: storage-" + parts[1];
        string catalog = Input("storage.yaml", File.ReadAllText(Sample("display-catalogs/storage.catalog.yaml"))
            .Replace("ja: 配置リージョン", "en: hidden-label"));
        var result = Plan(1, Input("first.yaml", yaml), catalog);
        Assert.Equal(result.GetRawText(), Plan(1, Input("second.yaml", reversed), catalog).GetRawText());
        var actions = Actions(result.GetProperty("groups")[1]);
        Assert.Equal("review /location", Assert.Single(actions, action => action.EndsWith(" /location", StringComparison.Ordinal)));
        Assert.DoesNotContain("stsample", result.GetRawText());
    }

    [Fact]
    public void RequiresLocalCatalogAndRejectsOutputAndInvalidFormats()
    {
        Assert.Contains("--catalog", Run(0, "--help"));
        string design = Sample("starter.yaml");
        Assert.Contains("catalog plan", Run(2, design));
        Assert.Contains("Usage", Run(2, design, "--format", "json"));
        foreach (string[] flags in new string[][] { ["--format", "yaml"], ["--strict"], ["--output", "hidden-path"], ["--azure", "hidden-id"] })
            Assert.Contains("Usage", Run(2, [design, "--catalog", Sample("display-catalogs"), .. flags]));
    }
}
