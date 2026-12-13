using System.Xml.Linq;
using ClosedXML.Excel;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class CatalogScaffoldTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    private string Output => Path.Combine(directory.FullName, "表示 catalog");
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    public void Dispose() => directory.Delete(true);

    private string Input(string yaml)
    {
        string path = Path.Combine(directory.FullName, "design.yaml");
        File.WriteAllText(path, yaml);
        return path;
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error, (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        return (code, output.ToString(), error.ToString());
    }

    private static CatalogSource[] Generate(string input, string output)
    {
        var result = Run("catalog", "scaffold", input, "--output", output);
        Assert.Empty(result.Error);
        Assert.Equal(0, result.Code);
        return Directory.GetFiles(output).Order(StringComparer.Ordinal)
            .Select(f => new CatalogSource(Path.GetFileName(f), LocalFiles.ReadUtf8(f))).ToArray();
    }

    [Fact]
    public void MergesTargetsWithoutCopyingValuesAndRepeatsByteForByte()
    {
        string spec = Sample("targets.yaml");
        var first = Generate(spec, Output);
        string other = Path.Combine(directory.FullName, "second");
        Directory.CreateDirectory(other);
        Assert.Equal(first, Generate(spec, other));
        Assert.Equal(2, first.Length);
        foreach (var source in first)
        {
            Assert.DoesNotContain('\r', source.Yaml);
            Assert.DoesNotContain("properties:", source.Yaml);
            Assert.DoesNotContain("policy:", source.Yaml);
            Assert.DoesNotContain("SUBSCRIPTION", source.Yaml);
            Assert.DoesNotContain("storage-app", source.Yaml);
            Assert.DoesNotContain("rg-data", source.Yaml);
            Assert.DoesNotContain("stsample", source.Yaml);
            Assert.DoesNotContain("Standard_ZRS", source.Yaml);
            Assert.DoesNotContain("japaneast", source.Yaml);
        }
        var storage = Assert.Single(first, f => f.Yaml.Contains("Microsoft.Storage/storageAccounts"));
        var errors = new List<Diagnostic>();
        var catalog = Catalog.Read(storage, errors);
        Assert.Empty(errors);
        Assert.NotNull(catalog);
        Assert.Equal(["/location", "/sku/name", "/properties/allowBlobPublicAccess",
            "/properties/supportsHttpsTrafficOnly", "/properties/publicNetworkAccess", "/properties/minimumTlsVersion"],
            catalog.Display.Keys);
        Assert.Empty(catalog.Properties);
        Assert.Empty(catalog.Policy);
        var matches = SpecificationValidator.Validate(File.ReadAllText(spec), "design.yaml", first);
        Assert.True(matches.Valid);
        Assert.Equal(3, matches.Catalogs!.Count);
        Assert.All(matches.Catalogs, m => Assert.Equal("matched", m.Status));
    }

    [Theory]
    [InlineData("starter.yaml", "/properties/capacity")]
    [InlineData("storage.yaml", "/location")]
    public void EditedLabelAppearsInAllReportsWithoutGrantingApiCoverage(string file, string pointer)
    {
        string spec = Sample(file);
        var source = Assert.Single(Generate(spec, Output));
        string edited = source.Yaml.Replace($"ja: \"{pointer}\"", "ja: 確認する設定");
        File.WriteAllText(Path.Combine(Output, source.File), edited);
        Assert.Equal(0, Run("validate", spec, "--catalog", Output).Code);
        var strict = Run("validate", spec, "--catalog", Output, "--strict");
        Assert.Equal(1, strict.Code);
        Assert.Contains("ISK406", strict.Output);
        foreach (string format in new[] { "html", "test-spec", "xlsx" })
        {
            string report = Path.Combine(directory.FullName, format == "xlsx" ? "design.xlsx" : format + ".html");
            Assert.Equal(0, Run("render", spec, "--catalog", Output, "--format", format, "--output", report).Code);
            if (format == "xlsx")
            {
                using var book = new XLWorkbook(report);
                Assert.Contains(book.Worksheets.SelectMany(s => s.CellsUsed()), c => c.GetString() == "確認する設定");
            }
            else
                Assert.Contains("確認する設定", XDocument.Load(report).Root!.Value);
        }
    }

    [Fact]
    public void EscapesYamlAndPointersAndStopsAtProtectedParents()
    {
        string spec = Input("""
            version: "1.0"
            metadata: {project: hidden-project, environment: demo}
            target: {provider: azure, subscriptionId: hidden-id, resourceGroup: hidden-group}
            resources:
              - id: hidden-logical
                name: hidden-name
                type: 'Example/odd#type'
                apiVersion: "true"
                expected:
                  'a/b~': [null, false, 0, "", {}, []]
                  '': null
                  'キー🌐": #': hidden-value
                  "line\nbreak": hidden-text
                  password: {hidden-child: hidden-secret}
                  pairs: [{name: apiKey, value: {hidden-field: hidden-value}}]
            """);
        var source = Assert.Single(Generate(spec, Output));
        Assert.DoesNotContain("hidden", source.Yaml);
        var errors = new List<Diagnostic>();
        var catalog = Catalog.Read(source, errors);
        Assert.Empty(errors);
        Assert.NotNull(catalog);
        Assert.Equal("true", catalog.Key.ApiVersion);
        Assert.Equal(["/a~1b~0/0", "/a~1b~0/1", "/a~1b~0/2", "/a~1b~0/3", "/a~1b~0/4", "/a~1b~0/5",
            "/", "/キー🌐\": #", "/line\nbreak", "/password", "/pairs/0/name", "/pairs/0/value"], catalog.Display.Keys);
    }

    [Fact]
    public void SameSuffixDifferentProvidersTypesAndApiVersionsRemainSeparate()
    {
        string input = Input("""
            version: "1.1"
            metadata: {project: test, environment: test}
            targets:
              - {id: a, name: a, provider: azure, scope: {subscriptionId: hidden, resourceGroup: hidden}}
              - {id: b, name: b, provider: example, scope: {accountId: hidden}}
            resources:
              - {id: r1, target: b, name: x, type: Test/CON, apiVersion: v1, expected: {x: hidden}}
              - {id: r2, target: a, name: x, type: Test/CON, apiVersion: v1, expected: {x: hidden}}
              - {id: r3, target: a, name: x, type: Test/CON, apiVersion: v2, expected: {x: hidden}}
              - {id: r4, target: a, name: x, type: '../../con', apiVersion: v1, expected: {x: hidden}}
            """);
        var sources = Generate(input, Output);
        Assert.Equal(4, sources.Length);
        Assert.Distinct(sources.Select(s => s.File), StringComparer.OrdinalIgnoreCase);
        Assert.All(sources, s => Assert.Matches(@"^[0-9]+-[a-zA-Z0-9]+\.catalog\.yaml$", s.File));
        var result = SpecificationValidator.Validate(File.ReadAllText(input), "design.yaml", sources);
        Assert.True(result.Valid);
        Assert.All(result.Catalogs!, match => Assert.Equal("matched", match.Status));
    }

    [Theory]
    [InlineData("type: Microsoft.Storage/storageAccounts", "type: 'invalid type'")]
    [InlineData("apiVersion: \"2025-08-01\"", "apiVersion: token=hidden")]
    [InlineData("location: japaneast", "'https://example:hidden@invalid/': true")]
    [InlineData("id: storage-logs", "id: storage-app")]
    [InlineData("location: japaneast", "location: [")]
    public void InvalidOrUnrepresentableInputLeavesNoPartialOutput(string before, string after)
    {
        string yaml = File.ReadAllText(Sample("targets.yaml")).Replace(before, after);
        string spec = Input(yaml);
        var result = Run("catalog", "scaffold", spec, "--output", Output);
        Assert.Equal(1, result.Code);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Error);
        if (after == "location: [")
            Assert.Contains("ISK101", result.Error);
        Assert.DoesNotContain("hidden", result.Error);
        Assert.False(Directory.Exists(Output));
    }

    [Fact]
    public void UsageHelpAndFileErrorsDoNotWrite()
    {
        string spec = Sample("starter.yaml");
        var help = Run("catalog", "scaffold", "--help");
        Assert.Equal(0, help.Code);
        Assert.Contains("--output", help.Output);
        Assert.Equal(2, Run("catalog", "scaffold", spec).Code);
        Assert.Equal(2, Run("catalog", "scaffold", "--output", Output).Code);
        Assert.Equal(2, Run("catalog", "scaffold", Sample("absent.yaml"), "--output", Output).Code);
        Assert.Equal(2, Run("catalog", "scaffold", "https://example.invalid/spec", "--output", Output).Code);
        Assert.Equal(2, Run("catalog", "scaffold", spec, "--output", "//example.invalid/share").Code);
        Assert.Empty(directory.GetFileSystemInfos());
    }

    [Fact]
    public void RefusesNonemptyDirectoryAndRollsBackOnlyNewFilesOnCollision()
    {
        Directory.CreateDirectory(Output);
        string file = Path.Combine(Output, "existing.yaml");
        File.WriteAllText(file, "untouched");
        Assert.Equal(2, Run("catalog", "scaffold", Sample("starter.yaml"), "--output", Output).Code);
        string fresh = Path.Combine(directory.FullName, "fresh");
        Assert.Throws<IOException>(() => LocalFiles.SaveCatalogs(fresh,
            [new("new.yaml", "new"), new("new.yaml", "conflict")]));
        Assert.Empty(Directory.GetFileSystemEntries(fresh));
        Assert.Equal(file, Assert.Single(Directory.GetFiles(Output)));
        Assert.Equal("untouched", File.ReadAllText(file));
    }
}
