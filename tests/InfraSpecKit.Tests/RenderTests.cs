using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using InfraSpecKit.Cli;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class RenderTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private string Output => Path.Combine(directory, "parameters.xlsx");
    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private string Input(string name, string content)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    private JsonElement Render(string input, int exit, params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["render", input, "--format", "xlsx", "--output", Output, "--json", .. options], output, error);
        Assert.Empty(error.ToString());
        Assert.Equal(exit, code);
        var json = JsonSerializer.Deserialize<JsonElement>(output.ToString());
        var schema = JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.schema.json")));
        Assert.True(schema.Evaluate(json).IsValid, output.ToString());
        Assert.Equal(exit == 0, json.GetProperty("valid").GetBoolean());
        return json;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StorageContainsAllValuesAndDesignMetadata(bool catalog)
    {
        Render(Sample("storage.yaml"), 0, catalog ? ["--catalog", Sample("catalogs")] : []);
        using (var package = SpreadsheetDocument.Open(Output, false))
            Assert.Empty(new OpenXmlValidator().Validate(package, TestContext.Current.CancellationToken)
                .Select(e => e.Description));

        using var book = new XLWorkbook(Output);
        Assert.Equal(["表紙", "リソース一覧", "storageAccounts"], book.Worksheets.Select(s => s.Name));
        Assert.Equal("SampleApplication", book.Worksheet(1).Cell("C8").GetString());
        Assert.Equal("production", book.Worksheet(1).Cell("C9").GetString());
        Assert.Equal("7", book.Worksheet(1).Cell("E6").GetString());
        Assert.Equal("storage-main", book.Worksheet(2).Cell("A5").GetString());
        Assert.Equal("storageAccounts", book.Worksheet(2).Cell("E5").GetString());
        var sheet = book.Worksheet(3);
        Assert.Equal(11, sheet.LastRowUsed()!.RowNumber());
        Assert.Equal("stsampleprod001", sheet.Cell("B5").GetString());
        Assert.Equal("可用性とセキュリティの確保", sheet.Cell("H5").GetString());
        Assert.Equal("SEC-001, AVL-001", sheet.Cell("I5").GetString());
        Assert.Equal("公開範囲は運用開始前に再確認", sheet.Cell("J5").GetString());
        Assert.Equal("/sku/name", sheet.Cell("D7").GetString());
        Assert.Equal("Standard_ZRS", sheet.Cell("G7").GetString());
        Assert.Equal(catalog ? "パブリック ネットワーク アクセス" : "/properties/publicNetworkAccess", sheet.Cell("D9").GetString());
        Assert.Equal("false", sheet.Cell("G10").GetString());
    }

    [Fact]
    public void PartialDisplayUsesOrderAndKeepsUnregisteredValues()
    {
        Render(Sample("widgets.yaml"), 0, "--catalog", Sample("catalogs"));
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet("widgets");
        Assert.Equal("Sizing", sheet.Cell("C5").GetString());
        Assert.Equal("容量", sheet.Cell("D5").GetString());
        Assert.Equal("/properties/capacity", sheet.Cell("E5").GetString());
        Assert.Equal("0", sheet.Cell("G5").GetString());
        Assert.Equal("/properties/featureEnabled", sheet.Cell("D6").GetString());
        Assert.Equal("false", sheet.Cell("G6").GetString());
    }

    private const string Header = """
        version: "1.0"
        metadata: {project: Example, environment: test}
        target: {provider: azure, subscriptionId: example, resourceGroup: rg-example}
        resources:
        """;

    [Fact]
    public void GroupsResourcesByFullTypeAndDisambiguatesSheetNames()
    {
        string yaml = Header;
        string[] types = ["A/items", "B/ITEMS", "A/items", "A/a:b?*", "A/" + new string('x', 40), "A/表紙"];
        for (int i = 0; i < types.Length; i++)
            yaml += $$"""

                  - id: item-{{i}}
                    name: n
                    type: "{{types[i]}}"
                    apiVersion: v1
                    expected: {x: {{i}}}
                """;
        Render(Input("multi.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        Assert.Equal(7, book.Worksheets.Count);
        Assert.Equal("item-2", book.Worksheet("items").Cell("A6").GetString());
        Assert.Equal("ITEMS (2)", book.Worksheet(2).Cell("E6").GetString());
        Assert.Equal("a_b__", book.Worksheet(5).Name);
        Assert.Equal(31, book.Worksheet(6).Name.Length);
        Assert.Equal("表紙 (2)", book.Worksheet(7).Name);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TextValuesRemainLiteralAndSecretsStayOutOfPackage(bool useCatalog)
    {
        string path = Input("example.yaml", Header + """

              - id: item
                name: "=2+2"
                type: Any/items
                apiVersion: v1
                design: {purpose: "+cmd", rationale: "Password=private-sentinel"}
                expected:
                  a/b~: [null, false, 0, "", [], {}, "0", "=1+1", "+2", "-3", "@SUM(A1)", "'literal"]
                  adminPassword: private-sentinel
                  credentials: {nested: private-sentinel}
                  custom: normal-text
                  internal: [private-data]
                  api_key: private-sentinel
                  link: "https://example.invalid/?sig=private-sentinel"
                  config: [{name: DB_PASSWORD, value: private-sentinel}]
            """);
        string catalog = Input("catalog.yaml", """
            formatVersion: "1.0"
            catalogVersion: "1"
            provider: azure
            resourceType: Any/items
            apiVersion: v1
            properties:
              - {path: /custom, type: string, sensitive: true}
              - {path: /adminPassword, type: string, sensitive: false}
            policy:
              - {path: /internal, sensitive: true}
            display:
              - {path: /custom, name: {en: Custom}, order: 1}
            """);
        var json = Render(path, 0, useCatalog ? ["--catalog", catalog] : []);
        Assert.DoesNotContain("private-sentinel", json.GetRawText());
        using (var book = new XLWorkbook(Output))
        {
            var sheet = book.Worksheet(3);
            var values = sheet.RowsUsed().Skip(3).ToDictionary(r => r.Cell(5).GetString(), r => r.Cell(7).GetString());
            string[] expected = ["null", "false", "0", "\"\"", "[]", "{}", "0", "=1+1", "+2", "-3", "@SUM(A1)", "'literal"];
            for (int i = 0; i < expected.Length; i++)
                Assert.Equal(expected[i], values[$"/a~1b~0/{i}"]);
            Assert.Equal(useCatalog ? "[MASKED]" : "normal-text", values["/custom"]);
            Assert.Equal(useCatalog ? "/custom" : "/a~1b~0/0", sheet.Cell("D5").GetString());
            Assert.Equal("[MASKED]", values["/adminPassword"]);
            Assert.Equal("[MASKED]", values["/config/0/value"]);
            Assert.Equal("=2+2", sheet.Cell("B5").GetString());
            Assert.Equal("[MASKED]", sheet.Cell("H5").GetString());
        }
        using var archive = ZipFile.OpenRead(Output);
        foreach (var part in archive.Entries.Where(e => e.FullName.EndsWith(".xml") || e.FullName.EndsWith(".rels")))
        {
            using var stream = part.Open();
            var xml = XDocument.Load(stream);
            Assert.DoesNotContain(xml.Descendants(), e => e.Name.LocalName == "f" || (string?)e.Attribute("TargetMode") == "External");
            Assert.DoesNotContain("private-sentinel", xml.ToString());
            if (useCatalog)
            {
                Assert.DoesNotContain("normal-text", xml.ToString());
                Assert.DoesNotContain("private-data", xml.ToString());
            }
        }
    }

    [Fact]
    public void InvalidInputsProduceDiagnosticsWithoutWritingReports()
    {
        Render(Sample("invalid.yaml"), 1);
        Render(Sample("widgets.yaml"), 1, "--catalog", Sample("invalid-catalog.yaml"));
        Render(Sample("widgets.yaml"), 1, "--catalog", Sample("catalogs"), "--strict");
        Render(Sample("missing.yaml"), 2);
        Assert.Empty(Directory.GetFiles(directory));
    }

    [Fact]
    public void ExcessiveCellTextFailsWithoutExposingOrTruncatingInput()
    {
        string spec = Input("long.yaml", File.ReadAllText(Sample("widgets.yaml"))
            .Replace("capacity: 0", "capacity: private-sentinel" + new string('x', 32768)));
        var result = Render(spec, 2);
        Assert.Equal("ISK003", result.GetProperty("diagnostics")[0].GetProperty("code").GetString());
        Assert.DoesNotContain("private-sentinel", result.GetRawText());
        Assert.Equal(spec, Assert.Single(Directory.GetFiles(directory)));
    }

    [Fact]
    public void DoesNotOverwriteExistingFileOrLeaveTemporaryFiles()
    {
        File.WriteAllText(Output, "keep");
        var json = Render(Sample("widgets.yaml"), 2);
        Assert.Equal("ISK003", json.GetProperty("diagnostics")[0].GetProperty("code").GetString());
        Assert.Equal("keep", File.ReadAllText(Output));
        Assert.Single(Directory.GetFiles(directory));
    }

    [Fact]
    public void RenderRequiresAnOutputPathAndSupportsDefaultFormat()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        string file = Sample("widgets.yaml");
        Assert.Equal(2, Program.Run(["render", file], output, error));
        Assert.Equal(2, Program.Run(["render", file, "--output", Output, "--format", "pdf"], output, error));
        Assert.Empty(output.ToString());
        Assert.Equal(0, Program.Run(["render", file, "--output", Output], output, error));
        Assert.Contains("Created parameters.xlsx", output.ToString());
        Assert.True(File.Exists(Output));
    }
}
