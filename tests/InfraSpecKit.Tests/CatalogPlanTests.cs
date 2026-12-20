using InfraSpecKit.Cli;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class CatalogPlanTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    public void Dispose() => directory.Delete(true);

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    private string Input(string name, string yaml)
    {
        string path = Path.Combine(directory.FullName, name);
        File.WriteAllText(path, yaml);
        return path;
    }

    private static string Run(int exit, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["catalog", "plan", .. args], output, error,
            (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        Assert.Equal(exit, code);
        Assert.DoesNotContain("hidden-", output.ToString());
        Assert.DoesNotContain("hidden-", error.ToString());
        Assert.Empty((exit == 2 ? output : error).ToString());
        return (exit == 2 ? error : output).ToString().ReplaceLineEndings("\n").TrimEnd();
    }

    [Fact]
    public void ListsOnlyMissingEntriesAndLeavesInputsUntouched()
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")).Replace("featureEnabled: false",
            "featureEnabled: false\n        retryCount: 3");
        string design = Input("hidden-design.yaml", yaml);
        string source = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"));
        string catalog = Input("hidden-catalog.yaml", source);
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
        Assert.Contains("ISK101", Run(2, Sample("targets.yaml"), "--catalog", Input("hidden-bad.yaml", "hidden-key: [")));
    }

    [Fact]
    public void RequiresLocalCatalogAndRejectsOutputAndMachineFormats()
    {
        Assert.Contains("--catalog", Run(0, "--help"));
        string design = Sample("starter.yaml");
        Assert.Contains("catalog plan", Run(2, design));
        foreach (string[] flags in new string[][] { ["--format", "json"], ["--strict"], ["--output", "hidden-path"], ["--azure", "hidden-id"] })
            Assert.Contains("Usage", Run(2, [design, "--catalog", Sample("display-catalogs"), .. flags]));
    }
}
