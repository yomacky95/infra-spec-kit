using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using InfraSpecKit.Cli;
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
        var schema = TestSchemas.Load("diagnostics");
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
        string title = catalog ? "ストレージ アカウント" : "storageAccounts";
        Assert.Equal(["設計概要", title, "API参照"], book.Worksheets.Select(s => s.Name));
        var overview = book.Worksheet(1);
        Assert.Equal("SampleApplication", overview.Cell("B2").GetString());
        Assert.Equal("production", overview.Cell("E2").GetString());
        Assert.Equal(7, overview.Cell("E8").GetDouble());
        Assert.Equal("storage-main", overview.Cell("D8").GetString());
        Assert.Equal(title, overview.Cell("B8").GetString());
        Assert.True(overview.Cell("B8").HasHyperlink);
        var sheet = book.Worksheet(2);
        Assert.True(sheet.TabActive);
        Assert.Equal("stsampleprod001", sheet.Cell("B3").GetString());
        Assert.Single(sheet.CellsUsed(), c => c.GetString() == "可用性とセキュリティの確保");
        Assert.Single(sheet.CellsUsed(), c => c.GetString() == "SEC-001, AVL-001");
        Assert.Single(sheet.CellsUsed(), c => c.GetString() == "公開範囲は運用開始前に再確認");
        Assert.Equal(catalog ? 4 : 3, sheet.LastColumnUsed()!.ColumnNumber());
        var reference = book.Worksheet(3);
        Assert.Equal(10, reference.LastRowUsed()!.RowNumber());
        Assert.Equal("/sku/name", reference.Cell("B6").GetString());
        Assert.Equal("Standard_ZRS", reference.Cell("C6").GetString());
        if (catalog)
        {
            Assert.Equal(["分類", "設定項目", "設計値", "設定の意味"],
                sheet.Row(9).Cells(1, 4).Select(c => c.GetString()));
            Assert.Equal("東日本", sheet.Cell("C10").GetString());
            Assert.Equal("標準・ゾーン冗長（ZRS）", sheet.Cell("C12").GetString());
            Assert.Contains("可用性ゾーン", sheet.Cell("D12").GetString());
            Assert.Equal("Blob の匿名アクセス", sheet.Cell("B14").GetString());
            Assert.Equal("許可しない", sheet.Cell("C14").GetString());
            Assert.Equal("false", reference.Cell("C8").GetString());
            Assert.DoesNotContain(sheet.CellsUsed(), c => c.GetString().StartsWith("/properties/"));
        }
        else
            Assert.Equal("/sku/name", sheet.Cell("B13").GetString());

        // Some previews omit the background. Every populated cell must work on white.
        foreach (var cell in book.Worksheets.SelectMany(s => s.CellsUsed()))
        {
            var color = cell.Style.Font.FontColor.Color;
            Assert.True(color.R < 120 && color.G < 120 && color.B < 140, cell.Address.ToString());
        }
    }

    [Fact]
    public void WorkbookExplicitlyAppliesFillsForPreviewers()
    {
        Render(Sample("storage.yaml"), 0, "--catalog", Sample("catalogs"));
        using var package = SpreadsheetDocument.Open(Output, false);
        var workbook = package.WorkbookPart!;
        var styles = workbook.WorkbookStylesPart!.Stylesheet;
        var formats = styles.CellFormats!.Elements<CellFormat>().ToArray();
        var fills = styles.Fills!.Elements<Fill>().ToArray();
        var sheet = workbook.Workbook.Descendants<Sheet>().Single(s => s.Name == "ストレージ アカウント");
        var detail = (WorksheetPart)workbook.GetPartById(sheet.Id!.Value!);
        foreach (var (address, color) in new[] { ("A9", "FFDCEAF6"), ("A10", "FFF0F5F9"), ("C10", "FFE6F5F0") })
        {
            var cell = detail.Worksheet.Descendants<Cell>().Single(c => c.CellReference == address);
            var format = formats[cell.StyleIndex!.Value];
            Assert.Equal(color, fills[format.FillId!.Value].PatternFill!.ForegroundColor!.Rgb!.Value);
            Assert.True(format.ApplyFill?.Value, address);
        }
    }

    [Theory]
    [InlineData("starter.yaml", "注文受付", "処理能力", "同時に受け付ける注文数", "10", "同時に処理できる注文の上限")]
    [InlineData("storage.yaml", "ストレージ アカウント", "基本設定", "配置リージョン", "東日本", "データを保存する主なリージョン")]
    public void DisplayOnlyCatalogPopulatesParameterSheet(string file, string title, string category,
        string name, string value, string description)
    {
        string yaml = File.ReadAllText(Sample(file)).Replace("expected:", "expected:\n      password: hidden-value");
        Render(Input(file, yaml), 0, "--catalog", Sample("display-catalogs"));
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet(title);
        var row = Assert.Single(sheet.RowsUsed(), r => r.Cell(2).GetString() == name);
        Assert.Equal([category, name, value, description], row.Cells(1, 4).Select(c => c.GetString()));
        Assert.Contains(sheet.CellsUsed(), c => c.GetString() == "[MASKED]");
        Assert.DoesNotContain(book.Worksheets.SelectMany(s => s.CellsUsed()), c => c.GetString().Contains("hidden-value"));
    }

    [Fact]
    public void HistorySampleLinksTheOverviewAndDatedDetails()
    {
        Render(Sample("change-history.yaml"), 0, "--catalog", Sample("catalogs"));
        using (var package = SpreadsheetDocument.Open(Output, false))
            Assert.Empty(new OpenXmlValidator().Validate(package, TestContext.Current.CancellationToken)
                .Select(e => e.Description));
        using var book = new XLWorkbook(Output);
        Assert.True(book.Worksheet("設計概要").Cell("A9").HasHyperlink);
        var sheet = book.Worksheet(2);
        Assert.Equal("変更履歴", sheet.Name);
        Assert.True(sheet.AutoFilter.IsEnabled);
        Assert.Equal("2026-12-13", sheet.Cell("A4").GetString());
        Assert.Equal("1.3", sheet.Cell("B4").GetString());
        Assert.Equal("セキュリティ担当", sheet.Cell("C4").GetString());
        Assert.Contains("A9", sheet.Cell("E4").GetHyperlink().InternalAddress);
        Assert.Contains("A4", sheet.Cell("E9").GetHyperlink().InternalAddress);
        Assert.Contains("最小 TLS", sheet.Cell("B10").GetString());
        Assert.Contains("版 1.3", sheet.Cell("A10").GetString());
        Assert.Equal(sheet.Cell("E9").GetHyperlink().InternalAddress, sheet.Cell("A10").GetHyperlink().InternalAddress);
        Assert.False(sheet.Cell("E5").HasHyperlink);
        Assert.Equal("2026-11-05", sheet.Cell("A7").GetString());
    }

    [Theory]
    [InlineData("date: 2025-02-29, summary: update", "/date")]
    [InlineData("date: 2026/01/02, summary: update", "/date")]
    [InlineData("date: 2026-01-01", "/summary")]
    [InlineData("date: 2026-01-01, summary: '  '", "/summary")]
    [InlineData("date: 2026-01-01, summary: update, revision: 1.0", "/revision")]
    [InlineData("date: 2026-01-01, summary: update, author: ' '", "/author")]
    [InlineData("date: 2026-01-01, summary: update, comment: text", "/comment")]
    [InlineData("date: 2026-01-01, summary: update, details: [item]", "/details")]
    public void InvalidHistoryIdentifiesTheFieldAndWritesNoFile(string change, string field)
    {
        string yaml = File.ReadAllText(Sample("storage.yaml")) + "\nchangeHistory: [{" + change + "}]";
        var errors = Render(Input("history.yaml", yaml), 1).GetProperty("diagnostics");
        Assert.Equal("/changeHistory/0" + field, errors[0].GetProperty("path").GetString());
        Assert.False(File.Exists(Output));
    }

    [Fact]
    public void HistoryPreservesLongTextLineBreaksAndSameDayOrder()
    {
        string summary = new string('変', 49) + "📘更新";
        string details = new string('あ', 319) + "📘" + new string('x', 33000)
            + string.Concat(Enumerable.Repeat("\n次の行", 260));
        string yaml = File.ReadAllText(Sample("storage.yaml")) + "\nchangeHistory:\n" +
            $"  - date: 2024-02-29\n    summary: {summary}\n    details: |-\n      {details.Replace("\n", "\n      ")}\n" +
            "  - {date: 2024-02-29, summary: second}";
        Render(Input("long-history.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        Assert.True(book.Worksheet(1).Cell("E1").HasHyperlink);
        Assert.True(book.Worksheet("storageAccounts").TabActive);
        var sheet = book.Worksheet("変更履歴");
        Assert.EndsWith("…", sheet.Cell("D4").GetString());
        Assert.Equal("second", sheet.Cell("D5").GetString());
        Assert.Equal(summary, sheet.Cell("B8").GetString());
        var rows = sheet.RowsUsed().Where(r => r.RowNumber() >= 9).ToArray();
        Assert.All(rows, r => Assert.True(r.Height < 400));
        Assert.All(rows, r => Assert.EndsWith("2024-02-29", r.Cell(1).GetString()));
        Assert.All(rows.Skip(1), r => Assert.Contains("続き", r.Cell(1).GetString()));
        Assert.Equal(details, string.Concat(rows.Select(r => r.Cell(2).GetString())));
    }

    [Fact]
    public void HistoryKeepsHeadingsWithTextAndSeparatesPrintAreas()
    {
        string lines = string.Join("\n", Enumerable.Range(1, 36).Select(i => $"      第{i}行"));
        string yaml = File.ReadAllText(Sample("change-history.yaml")).ReplaceLineEndings("\n")
            .Replace("\ntargets:", $"\n{lines}\ntargets:");
        Render(Input("pages.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet("変更履歴");
        var pages = sheet.PageSetup.PrintAreas.ToArray();
        Assert.True(pages.Length > 1);
        Assert.Equal(sheet.RowsUsed().Skip(2).Select(r => r.RowNumber()),
            pages.SelectMany(page => page.RowsUsed()).Select(r => r.RowNumber()));
        for (int i = 1; i < pages.Length; i++)
            Assert.True(pages[i].FirstRow().RowNumber() > pages[i - 1].LastRow().RowNumber() + 1);
        var headings = sheet.RowsUsed().Where(r => r.Cell(5).GetString().EndsWith("一覧へ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, headings.Length);
        foreach (var heading in headings)
        {
            var area = Assert.Single(pages, p => p.Contains(heading.Cell(1)));
            var paragraph = sheet.Cell(heading.RowNumber() + 1, 1);
            Assert.True(area.Contains(paragraph));
            Assert.Equal(heading.Cell(5).GetHyperlink().InternalAddress, paragraph.GetHyperlink().InternalAddress);
        }
    }

    [Fact]
    public void SameDayHistoryWithoutVersionsHasDistinctReferencesOnPaper()
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")) + """

            changeHistory:
              - {date: 2024-02-29, summary: first, details: one}
              - {date: 2024-02-29, summary: second, details: two}
            """;
        Render(Input("same-day.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet("変更履歴");
        for (int i = 0; i < 2; i++)
        {
            var index = sheet.Cell(4 + i, 5);
            var body = sheet.Cell(8 + 3 * i, 1);
            Assert.Equal($"詳細 {i + 1}", index.GetString());
            Assert.Contains(index.GetString(), body.GetString());
            Assert.EndsWith("A" + (4 + i), body.GetHyperlink().InternalAddress);
        }
    }

    [Fact]
    public void HistoryHandlesNameConflictsRedactionAndLiteralText()
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")).Replace("/widgets", "/変更履歴") + """

            changeHistory:
              - date: 2026-01-01
                author: '=1+1'
                summary: '=2+2'
                details: |
                  password=private-sentinel
            """;
        Render(Input("protected.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet("変更履歴");
        Assert.Equal("変更履歴 (2)", book.Worksheet(3).Name);
        Assert.Equal("=2+2", sheet.Cell("D4").GetString());
        Assert.DoesNotContain(sheet.CellsUsed(), c => c.HasFormula);
        Assert.Contains(sheet.CellsUsed(), c => c.GetString() == "[MASKED]");
        using var archive = ZipFile.OpenRead(Output);
        foreach (var entry in archive.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            Assert.DoesNotContain("private-sentinel", reader.ReadToEnd());
        }
    }

    [Fact]
    public void EmptyHistoryLeavesLegacySheetsUnchanged()
    {
        string yaml = File.ReadAllText(Sample("widgets.yaml")) + "\nchangeHistory: []";
        Render(Input("empty.yaml", yaml), 0);
        using var book = new XLWorkbook(Output);
        Assert.Equal(["設計概要", "widgets", "API参照"], book.Worksheets.Select(s => s.Name));
    }

    [Fact]
    public void PartialDisplayKeepsUnregisteredValues()
    {
        Render(Sample("widgets.yaml"), 0, "--catalog", Sample("catalogs"));
        using var book = new XLWorkbook(Output);
        var sheet = book.Worksheet("widgets");
        Assert.Equal("基本設定", sheet.Cell("A7").GetString());
        Assert.Equal("容量", sheet.Cell("B7").GetString());
        Assert.Equal("/properties/capacity", book.Worksheet(3).Cell("B4").GetString());
        Assert.Equal("0", sheet.Cell("C7").GetString());
        Assert.Equal("/properties/featureEnabled", sheet.Cell("B8").GetString());
        Assert.Equal("false", sheet.Cell("C8").GetString());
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
        string[] types = ["A/items", "B/ITEMS", "A/items", "A/a:b?*", "A/" + new string('x', 40), "A/設計概要"];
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
        Assert.Equal("item-2", book.Worksheet("items").Cell("B10").GetString());
        Assert.Equal("ITEMS (2)", book.Worksheet(1).Cell("B9").GetString());
        Assert.Equal("a_b__", book.Worksheet(4).Name);
        Assert.Equal(31, book.Worksheet(5).Name.Length);
        Assert.Equal("設計概要 (2)", book.Worksheet(6).Name);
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
              - path: /custom
                name: {en: Custom}
                order: 1
                valueLabels: [{value: normal-text, label: secret-alias, description: private-alias}]
            """);
        var json = Render(path, 0, useCatalog ? ["--catalog", catalog] : []);
        Assert.DoesNotContain("private-sentinel", json.GetRawText());
        using (var book = new XLWorkbook(Output))
        {
            var sheet = book.Worksheet(3);
            var values = sheet.RowsUsed().Skip(3).ToDictionary(r => r.Cell(2).GetString(), r => r.Cell(3).GetString());
            string[] expected = ["null", "false", "0", "\"\"", "[]", "{}", "0", "=1+1", "+2", "-3", "@SUM(A1)", "'literal"];
            for (int i = 0; i < expected.Length; i++)
                Assert.Equal(expected[i], values[$"/a~1b~0/{i}"]);
            Assert.Equal(useCatalog ? "[MASKED]" : "normal-text", values["/custom"]);
            Assert.Equal(useCatalog ? "/custom" : "/a~1b~0/0", sheet.Cell("B4").GetString());
            Assert.Equal("[MASKED]", values["/adminPassword"]);
            Assert.Equal("[MASKED]", values["/config/0/value"]);
            Assert.Equal("=2+2", book.Worksheet(2).Cell("B3").GetString());
            Assert.Equal("[MASKED]", book.Worksheet(2).Cell("B6").GetString());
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
                Assert.DoesNotContain("secret-alias", xml.ToString());
                Assert.DoesNotContain("private-alias", xml.ToString());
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
        Render(Sample("starter.yaml"), 1, "--catalog", Sample("display-catalogs"), "--strict");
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
