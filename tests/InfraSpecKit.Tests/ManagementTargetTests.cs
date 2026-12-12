using System.IO.Compression;
using System.Text.Json;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using InfraSpecKit.Cli;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class ManagementTargetTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private string Output => Path.Combine(directory, "targets.xlsx");
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    public void Dispose() => Directory.Delete(directory, true);

    private const string Mixed = """
        version: "1.1"
        metadata: {project: Demo, environment: test}
        targets:
          - id: az
            provider: azure
            name: Shared
            scope: {subscriptionId: hidden-sub, subscriptionName: Finance}
          - id: ex
            provider: example
            name: Shared
            scope: {accountId: hidden-account, region: west}
        resources:
          - {id: first, name: item, target: az, type: Any/items, apiVersion: v1, expected: {size: 3}}
          - {id: second, name: item, target: ex, type: Any/items, apiVersion: v1, expected: {size: 4}}
        """;

    private JsonElement Render(string yaml, int exit, params string[] options)
    {
        string input = Path.Combine(directory, "design.yaml");
        File.WriteAllText(input, yaml);
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        int code = Program.Run(["render", input, "--output", Output, "--json", .. options], stdout, stderr);
        Assert.Empty(stderr.ToString());
        Assert.Equal(exit, code);
        Assert.Equal(exit == 0, File.Exists(Output));
        var result = JsonSerializer.Deserialize<JsonElement>(stdout.ToString());
        var schema = JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.schema.json")));
        Assert.True(schema.Evaluate(result).IsValid, stdout.ToString());
        Assert.DoesNotContain("hidden-", stdout.ToString());
        return result;
    }

    [Theory]
    [InlineData("id: ex", "id: az", "ISK501", "/targets/1/id")]
    [InlineData("target: ex", "target: AZ", "ISK502", "/resources/1/target")]
    [InlineData("target: az, ", "", "ISK201", "/resources/0/target")]
    [InlineData("subscriptionId: hidden-sub, ", "", "ISK201", "/targets/0/scope/subscriptionId")]
    [InlineData("accountId: hidden-account, ", "", "ISK201", "/targets/1/scope/accountId")]
    [InlineData("region: west", "resourceGroup: west", "ISK202", "/targets/1/scope/resourceGroup")]
    [InlineData("subscriptionName: Finance", "subscriptionName: 12", "ISK203", "/targets/0/scope/subscriptionName")]
    [InlineData("provider: azure", "provider: aws", "ISK204", "/targets/0/provider")]
    [InlineData("scope: {accountId: hidden-account, region: west}", "scope: null", "ISK203", "/targets/1/scope")]
    [InlineData("name: Shared", "name: ''", "ISK204", "/targets/0/name")]
    [InlineData("targets:", "target: {provider: azure, subscriptionId: a, resourceGroup: b}\ntargets:", "ISK202", "/target")]
    public void RejectsInvalidTargets(string before, string after, string code, string path)
    {
        var errors = Render(Mixed.Replace(before, after), 1).GetProperty("diagnostics").EnumerateArray();
        var error = Assert.Single(errors, d => d.GetProperty("path").GetString() == path);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.True(error.GetProperty("line").GetInt32() > 0);
    }

    [Fact]
    public void LegacyDocumentCannotDeclareResourceTargets()
    {
        string yaml = File.ReadAllText(Sample("storage.yaml")).Replace("id: storage-main", "id: storage-main\n    target: az");
        var errors = Render(yaml, 1).GetProperty("diagnostics");
        Assert.Equal("/resources/0/target", errors[0].GetProperty("path").GetString());
    }

    [Fact]
    public void LegacyInputRejectsIdDisclosure()
    {
        var result = Render(File.ReadAllText(Sample("storage.yaml")), 1, "--include-scope-ids");
        Assert.Equal("ISK503", result.GetProperty("diagnostics")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void ValidateAndRenderRejectDuplicateDisplayFiles()
    {
        string path = Directory.CreateDirectory(Path.Combine(directory, "providers")).FullName;
        const string display = """
            provider: azure
            displayName: Cloud
            scopeFields: [{key: resourceGroup, label: Group, order: 1}]
            """;
        File.WriteAllText(Path.Combine(path, "a.yml"), display);
        File.WriteAllText(Path.Combine(path, "b.yaml"), display);
        var result = Render(Mixed, 1, "--providers", path);
        using var output = new StringWriter();
        Assert.Equal(1, Program.Run(["validate", Path.Combine(directory, "design.yaml"), "--providers", path,
            "--format", "json"], output, TextWriter.Null));
        Assert.True(JsonElement.DeepEquals(result, JsonSerializer.Deserialize<JsonElement>(output.ToString())));
        Assert.Equal("ISK503", result.GetProperty("diagnostics")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void CatalogSelectionAndWorksheetsAreScopedByProvider()
    {
        const string template = """
            formatVersion: "1.0"
            catalogVersion: "1"
            provider: azure
            resourceType: Any/items
            apiVersion: v1
            properties: [{path: /size, type: integer, allowedValues: [3]}]
            """;
        string catalogs = Directory.CreateDirectory(Path.Combine(directory, "catalogs")).FullName;
        File.WriteAllText(Path.Combine(catalogs, "az.yaml"), template);
        File.WriteAllText(Path.Combine(catalogs, "ex.yaml"), template.Replace("azure", "example").Replace("[3]", "[4]"));
        var result = Render(Mixed, 0, "--catalog", catalogs, "--strict");
        Assert.Equal(["az.yaml", "ex.yaml"], result.GetProperty("catalogs").EnumerateArray()
            .Select(c => c.GetProperty("file").GetString()));
        using var book = new XLWorkbook(Output);
        Assert.Equal(["設計概要", "管理対象一覧", "リソース一覧", "items", "items (2)", "API参照"],
            book.Worksheets.Select(s => s.Name));
        Assert.Contains(book.Worksheet("items").CellsUsed(), c => c.GetString() == "Finance");
        Assert.Contains(book.Worksheet("items (2)").CellsUsed(), c => c.GetString() == "west");
        Assert.Equal("Shared  (ex)", book.Worksheet("リソース一覧").Cell("C5").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyExplicitOptInCanIncludeScopeIds(bool include)
    {
        string path = Path.Combine(directory, "display.yaml");
        File.WriteAllText(path, """
            provider: azure
            displayName: Cloud
            scopeFields:
              - {key: subscriptionId, label: ID, order: 30, visibleByDefault: true}
              - {key: subscriptionName, label: 契約, order: 10}
            """);
        Render(Mixed, 0, include ? ["--providers", path, "--include-scope-ids"] : ["--providers", path]);
        using var zip = ZipFile.OpenRead(Output);
        string xml = string.Join("", zip.Entries.Select(e =>
        {
            using var reader = new StreamReader(e.Open());
            return reader.ReadToEnd();
        }));
        Assert.Equal(include, xml.Contains("hidden-sub"));
        Assert.Equal(include, xml.Contains("hidden-account"));
        using var book = new XLWorkbook(Output);
        Assert.Equal("契約", book.Worksheet("管理対象一覧").Cell("C3").GetString());
    }

    [Theory]
    [InlineData("subscriptionName")]
    [InlineData("typo")]
    public void BadProviderFieldsAreNeverIgnored(string key)
    {
        string path = Path.Combine(directory, "bad.yaml");
        File.WriteAllText(path, $$"""
            provider: azure
            displayName: Azure
            scopeFields:
              - {key: subscriptionName, label: A, order: 1}
              - {key: {{key}}, label: B, order: 2}
            """);
        var errors = Render(Mixed, 1, "--providers", path).GetProperty("diagnostics");
        Assert.Equal("ISK503", errors[0].GetProperty("code").GetString());
    }

    [Fact]
    public void MixedSampleDoesNotBorrowTheAzureCatalogForExample()
    {
        var result = Render(File.ReadAllText(Sample("mixed-targets.yaml")), 0, "--catalog", Sample("catalogs"));
        Assert.Equal(["matched", "notFound"], result.GetProperty("catalogs").EnumerateArray()
            .Select(c => c.GetProperty("status").GetString()));
        using var book = new XLWorkbook(Output);
        var list = book.Worksheet("管理対象一覧");
        Assert.Contains(list.CellsUsed(), c => c.GetString() == "リージョン");
        Assert.Contains(list.CellsUsed(), c => c.GetString() == "リソースグループ");
    }

    [Fact]
    public void OverviewAndInventoryLinkToEachResourceAndScope()
    {
        Render(File.ReadAllText(Sample("targets.yaml")), 0, "--catalog", Sample("catalogs"));
        using (var package = SpreadsheetDocument.Open(Output, false))
            Assert.Empty(new OpenXmlValidator().Validate(package, TestContext.Current.CancellationToken)
                .Select(e => e.Description));
        using var book = new XLWorkbook(Output);
        Assert.True(book.Worksheet("設計概要").Cell("A7").HasHyperlink);
        var targets = book.Worksheet("管理対象一覧");
        Assert.Equal("rg-monitoring", targets.Cell("D5").GetString());
        Assert.Equal("rg-network", targets.Cell("D6").GetString());
        var list = book.Worksheet("リソース一覧");
        Assert.True(list.AutoFilter.IsEnabled);
        Assert.True(list.Cell("C5").HasHyperlink);
        Assert.NotEqual(list.Cell("B4").GetHyperlink().InternalAddress, list.Cell("B5").GetHyperlink().InternalAddress);
        var storage = book.Worksheet("ストレージ アカウント");
        Assert.Contains(storage.CellsUsed(), c => c.GetString() == "rg-monitoring");
        Assert.Contains(storage.CellsUsed(), c => c.GetString() == "rg-data");
    }
}
