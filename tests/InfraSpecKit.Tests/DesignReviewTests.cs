using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class DesignReviewTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(directory, true);
    private string Local(string file) => Path.Combine(directory, file);
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    private static string Widgets => File.ReadAllText(Sample("widgets.yaml")).ReplaceLineEndings("\n");
    private string Input(string file, string yaml)
    {
        File.WriteAllText(Local(file), yaml);
        return Local(file);
    }

    private static string Run(int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        Assert.True(code == expected, $"Expected {expected}, got {code}. {output} {error}");
        return output.ToString();
    }

    private static DesignReview Review(string before, string after, params CatalogSource[] catalogs)
    {
        var result = SpecificationValidator.ReadDesign(after, "new.yaml", out var design,
            catalogs.Length > 0 ? catalogs : null, baseline: before);
        Assert.True(result.Valid, string.Join(", ", result.Diagnostics));
        return Assert.IsType<DesignReview>(design!.Review);
    }

    [Theory]
    [InlineData("0", "\"0\"", "型変更")]
    [InlineData("false", "0", "型変更")]
    [InlineData("null", "\"\"", "型変更")]
    [InlineData("0", "1", "変更")]
    public void UsesTypedValues(string old, string current, string kind)
    {
        string With(string s) => Widgets.Replace("capacity: 0", "capacity: " + s);
        Assert.Equal(kind, Assert.Single(Review(With(old), With(current)).Lines).Kind);
    }

    [Fact]
    public void MissingAndNullAreDifferentAndTheBranchCountsOnce()
    {
        string withNull = Widgets + "        extra: null\n";
        string withObject = Widgets + "        extra: {one: false, two: 0}\n";
        Assert.Equal("追加", Assert.Single(Review(Widgets, withNull).Lines).Kind);
        Assert.Null(Assert.Single(Review(withNull, Widgets).Lines).ResourceIndex);
        Assert.Equal("型変更", Assert.Single(Review(withNull, withObject).Lines).Kind);
        var review = Review(Widgets, withObject, Draft());
        Assert.Equal(2, review.Catalogs.Single().Edits.Count(e => e.Changes.SequenceEqual([1])));
        Assert.Equal("追加", Assert.Single(review.Lines).Kind);
    }

    private static CatalogSource Draft()
    {
        SpecificationValidator.ReadDesign(Widgets, "widgets.yaml", out var design);
        return Assert.Single(CatalogScaffold.Create(design!));
    }

    [Fact]
    public void CatalogPlanSeparatesExistingWorkAndDeduplicatesByGroup()
    {
        string after = File.ReadAllText(Sample("widgets-retry.yaml"));
        var draft = Draft();
        var group = Assert.Single(Review(Widgets, after, draft).Catalogs);
        Assert.Equal(3, group.Edits.Count);
        Assert.Equal(2, group.Edits.Count(e => e.Action == "UPDATE" && e.Changes.Count == 0));
        Assert.Equal("/properties/retryCount", Assert.Single(group.Edits, e => e.Action == "ADD" && e.Changes.SequenceEqual([1])).Path);
        var updated = draft with { Yaml = draft.Yaml + "\n  - path: /properties/retryCount\n    name: {ja: 再試行回数}\n" };
        var fixedNames = Review(Widgets, after, updated);
        Assert.Contains("変更分 0件", fixedNames.CatalogSummary);
        Assert.Contains("新版全体 2件", fixedNames.CatalogSummary);
        Assert.Contains("再試行回数", Assert.Single(fixedNames.Lines).Location);
        var reverse = Review(after, Widgets, updated);
        Assert.DoesNotContain("再試行回数", Assert.Single(reverse.Lines).Location);
        Assert.All(reverse.Catalogs.Single().Edits, e => Assert.Empty(e.Changes));

        string Duplicate(string text) => text.TrimEnd() + "\n" + text[text.IndexOf("  - id:", StringComparison.Ordinal)..]
            .Replace("id: widget", "id: second");
        var duplicated = Review(Duplicate(Widgets), Duplicate(after), draft);
        Assert.Equal([1, 2], Assert.Single(duplicated.Catalogs.Single().Edits, e => e.Action == "ADD").Changes);
        Assert.Equal(3, duplicated.Catalogs.Single().Edits.Count);
    }

    [Fact]
    public void CatalogStatusAndProtectedEdits()
    {
        string after = Widgets + "        token: {hidden: sample}\n";
        var draft = Draft();
        Assert.Contains("未指定", Review(Widgets, after).CatalogSummary);
        Assert.Equal("型未登録", Review(Widgets, after, draft with { Yaml = draft.Yaml.Replace("widgets", "other") }).Catalogs.Single().Heading);
        Assert.Equal("API 版不一致", Review(Widgets, after, draft with { Yaml = draft.Yaml.Replace("2099", "2098") }).Catalogs.Single().Heading);
        var review = Review(Widgets, after, draft);
        var edit = Assert.Single(review.Catalogs.Single().Edits, e => e.Action == "REVIEW");
        Assert.Equal([1], edit.Changes);
        Assert.Null(Assert.Single(review.Lines).ResourceIndex);
    }

    [Theory]
    [InlineData("html")]
    [InlineData("test-spec")]
    public void ArrayLinksBelongToTheNewSideOnly(string format)
    {
        string current = File.ReadAllText(Sample("keyed-arrays.yaml"));
        string swapped = Input("swap.yaml", current.Replace("west, capacity: 20", "north, capacity: 20"));
        var doc = RenderHtml(format, Sample("keyed-arrays.yaml"), swapped);
        var added = Element(doc, "change1");
        Assert.Contains("追加", added.Value);
        string destination = Assert.Single(added.Descendants("a")).Attribute("href")!.Value;
        Assert.Contains("/properties/routes/1/capacity", Element(doc, destination[1..]).Value);
        Assert.Contains("差分 1 へ戻る", Element(doc, destination[1..]).Value);
        var removed = Element(doc, "change2");
        Assert.Contains("旧版のみ", removed.Value);
        Assert.Empty(removed.Descendants("a"));
        Assert.DoesNotContain("north", doc.Root!.Value);
        Assert.DoesNotContain("west", doc.Root.Value);
        Assert.Contains("未実行", doc.Root.Value);
        var moved = RenderHtml(format, Sample("keyed-arrays-before.yaml"), Sample("keyed-arrays.yaml"));
        Assert.Contains("旧 /properties/routes/0/capacity\n新 /properties/routes/1/capacity", Element(moved, "change1").Value);
        string reorder = File.ReadAllText(Sample("keyed-arrays-before.yaml")).Replace("west, capacity: 15", "west, capacity: 20");
        Assert.Empty(Review(reorder, current).Lines);
    }

    private static XElement Element(XDocument doc, string id) =>
        Assert.Single(doc.Descendants(), node => node.Attribute("id")?.Value == id);

    private XDocument RenderHtml(string format, string before, string after, params string[] extra)
    {
        string path = Local(Guid.NewGuid() + ".html");
        Run(0, ["render", after, "--baseline", before, "--format", format, "--output", path, .. extra]);
        var doc = XDocument.Load(path);
        var ids = doc.Descendants().Attributes("id").Select(a => "#" + a.Value).ToArray();
        Assert.Distinct(ids);
        Assert.All(doc.Descendants("a"), link => Assert.Contains(link.Attribute("href")!.Value, ids));
        Assert.Empty(doc.Descendants("script"));
        return doc;
    }

    [Fact]
    public void ExcelLinksTargetTheRightRowsEvenWithRepeatedNamesAndPageBreaks()
    {
        string Fields(int n) => string.Join("", Enumerable.Range(0, 60).Select(i => $"        field{i}: {(i == 59 ? n : 0)}\n"));
        string Make(int n)
        {
            string yaml = Widgets + Fields(n);
            return yaml.TrimEnd() + "\n" + yaml[yaml.IndexOf("  - id:", StringComparison.Ordinal)..]
                .Replace("id: widget", "id: other");
        }
        string file = Local("changes.xlsx");
        Run(0, "render", Input("new.yaml", Make(1)), "--baseline", Input("before.yaml", Make(0)), "--output", file);
        using (var package = SpreadsheetDocument.Open(file, false))
            Assert.Empty(new OpenXmlValidator().Validate(package, TestContext.Current.CancellationToken)
                .Select(error => error.Description));
        using var book = new XLWorkbook(file);
        var changes = book.Worksheet("設計差分");
        Assert.Equal("設計差分 2件", changes.Cell("A2").GetString());
        Assert.Equal(XLPageOrientation.Landscape, changes.PageSetup.PageOrientation);
        Assert.Equal(XLPaperSize.A4Paper, changes.PageSetup.PaperSize);
        var sheet = book.Worksheet("widgets");
        Assert.True(sheet.PageSetup.PrintAreas.Count() > 1);
        var rows = sheet.CellsUsed().Where(c => c.GetString() == "/properties/field59").ToArray();
        Assert.Equal(2, rows.Length);
        foreach (var (i, cell) in rows.Index())
        {
            var link = changes.Cell(5 + i, 6).GetHyperlink();
            Assert.EndsWith("A" + cell.Address.RowNumber, link.InternalAddress);
            var back = sheet.Cell(cell.Address.RowNumber, 1);
            Assert.Contains($"差分 {i + 1}", back.GetString());
            Assert.EndsWith("A" + (5 + i), back.GetHyperlink().InternalAddress);
        }
        Assert.True(book.Worksheet("API参照").Cell("A4").HasHyperlink);
    }

    [Fact]
    public void MultiTargetAndChangeHistoryRemainIndependent()
    {
        string path = Local("changes.xlsx");
        Run(0, "render", Sample("targets.yaml"), "--baseline", Sample("change-history.yaml"), "--output", path);
        using var book = new XLWorkbook(path);
        var changes = book.Worksheet("設計差分");
        Assert.Equal("設計差分 8件", changes.Cell("A2").GetString());
        Assert.Contains("業務データ", changes.Cell("B5").GetString());
        Assert.Contains("AVL-001", changes.Cell("E5").GetString());
        Assert.Contains("監査ログ", changes.Cell("B6").GetString());
        Assert.False(changes.Cell("F11").HasHyperlink);
        Assert.Contains("旧 /sku", changes.Cell("D11").GetString());
        Assert.Contains(book.Worksheet("管理対象一覧").CellsUsed(), c => c.HasHyperlink);
        Run(0, "render", Sample("change-history.yaml"), "--baseline", Sample("change-history.yaml"), "--output", Local("same.xlsx"));
        using var same = new XLWorkbook(Local("same.xlsx"));
        Assert.Equal("変更なし", same.Worksheet("設計差分").Cell("A2").GetString());
        Assert.True(same.Worksheets.Contains("変更履歴"));
    }

    [Fact]
    public void LabelsAndOldValuesAreNeverExecutable()
    {
        var before = Input("before.yaml", Widgets + "        password: {hidden-child: hidden-old}\n        payload: hidden-value\n");
        var after = Input("after.yaml", Widgets + "        password: {hidden-child: hidden-new}\n        payload: '=1+2'\n");
        var catalog = Input("display.yaml", Draft().Yaml + "\n  - path: /properties/payload\n    name: {ja: '=1+<script>あ'}\n");
        var doc = RenderHtml("html", before, after, "--catalog", catalog);
        Assert.DoesNotContain("hidden-", doc.Root!.Value);
        Assert.Contains("=1+<script>あ", Element(doc, "changes").Value);
        Run(0, "render", after, "--baseline", before, "--catalog", catalog, "--output", Local("secure.xlsx"));
        using var book = new XLWorkbook(Local("secure.xlsx"));
        Assert.All(book.Worksheets.SelectMany(sheet => sheet.CellsUsed()), cell =>
        {
            Assert.False(cell.HasFormula);
            Assert.DoesNotContain("hidden-", cell.GetString());
            if (cell.HasHyperlink)
                Assert.False(cell.GetHyperlink().IsExternal);
        });
    }

    [Fact]
    public void MarkdownIsCountsOnlyAndEvidenceIsUnchanged()
    {
        string[] args = ["diff", Sample("change-history.yaml"), Sample("targets.yaml")];
        string plain = Run(0, [.. args, "--evidence", Local("plain.json")]);
        Assert.Equal(plain, Run(0, [.. args, "--report", Local("review.html"), "--evidence", Local("with.json"), "--markdown", Local("review.md")]));
        Assert.Equal(plain, Run(0, [.. args, "--markdown", Local("single.md")]));
        Assert.Equal(File.ReadAllBytes(Local("plain.json")), File.ReadAllBytes(Local("with.json")));
        string text = File.ReadAllText(Local("review.md"));
        Assert.Equal(text, File.ReadAllText(Local("single.md")));
        Assert.Contains("設計差分 8件", text);
        Assert.Contains("| 合計 | 4 | 3 | 1 | 0 | 8 |", text);
        Assert.Contains("未実行", text);
        foreach (string value in new[] { "storage", ".yaml", "/sku", "AVL-001", "業務データ", "https:" })
            Assert.DoesNotContain(value, text);
        Run(0, "diff", Sample("widgets.yaml"), Sample("widgets.yaml"), "--markdown", Local("zero.md"));
        Assert.Contains("設計差分 0件", File.ReadAllText(Local("zero.md")));
        Run(2, [.. args, "--markdown", Local("single.md"), "--report", Local("unused.html")]);
        Assert.False(File.Exists(Local("unused.html")));
        Assert.Equal(text, File.ReadAllText(Local("single.md")));
        Run(2, [.. args, "--markdown", Local("bad.html"), "--report", Local("bad.html")]);
        Assert.False(File.Exists(Local("bad.html")));
        Run(2, "diff", Sample("invalid.yaml"), Sample("widgets.yaml"), "--markdown", Local("invalid.md"));
        Assert.False(File.Exists(Local("invalid.md")));
    }

    [Theory]
    [InlineData("invalid.yaml", 1)]
    [InlineData("absent.yaml", 2)]
    public void BaselineErrorsStopBeforeOutput(string file, int code)
    {
        string json = Run(code, "render", Sample("widgets.yaml"), "--baseline", Sample(file), "--output", Local("invalid.xlsx"), "--json");
        var diagnostics = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(TestSchemas.Load("diagnostics").Evaluate(diagnostics).IsValid);
        Assert.False(diagnostics.GetProperty("valid").GetBoolean());
        Assert.False(File.Exists(Local("invalid.xlsx")));
    }

    [Fact]
    public void ProtectedIdCollisionIsRejectedBeforeRendering()
    {
        string OldOrNew(string label) => Widgets.Replace("id: widget", $"id: token=hidden-{label}");
        string output = Run(1, "render", Input("after.yaml", OldOrNew("new")),
            "--baseline", Input("before.yaml", OldOrNew("old")), "--json", "--output", Local("collision.xlsx"));
        Assert.Contains("ISK401", output);
        Assert.DoesNotContain("hidden-", output);
        Assert.False(File.Exists(Local("collision.xlsx")));
    }

    [Fact]
    public void MatchingCatalogProtectsNestedChanges()
    {
        var catalog = new CatalogSource("sensitive.yaml", """
            formatVersion: "1.0"
            catalogVersion: demo
            provider: azure
            resourceType: Example.Provider/widgets
            apiVersion: "2099-01-01"
            properties:
              - path: /properties/private
                type: object
                sensitive: true
            """);
        string before = Widgets + "        private: {hidden: 2}\n";
        string current = Widgets + "        private: {hidden: 3}\n";
        var review = Review(before, current, catalog);
        Assert.Equal("保護対象", Assert.Single(review.Lines).Location);
        Assert.Null(review.Lines[0].ResourceIndex);
        var parent = Assert.Single(review.Catalogs.Single().Edits, e => e.Action == "REVIEW");
        Assert.Equal("/properties/private", parent.Path);
        Assert.Equal([1], parent.Changes);
        var doc = RenderHtml("html", Input("before.yaml", before), Input("new.yaml", current),
            "--catalog", Input("catalog.yaml", catalog.Yaml));
        Assert.DoesNotContain("/private/hidden", doc.Root!.Value);
    }

    [Fact]
    public void ReservedSheetNameAndLongPathsKeepDestinations()
    {
        string path = new('長', 420);
        string before = Widgets.Replace("/widgets", "/設計差分");
        string after = before + $"        {path}: 1\n";
        Run(0, "render", Input("after.yaml", after), "--baseline", Input("before.yaml", before),
            "--output", Local("long.xlsx"));
        using var book = new XLWorkbook(Local("long.xlsx"));
        var sheet = book.Worksheet("設計差分");
        Assert.Contains("設計差分 (2)", sheet.Cell("F5").GetHyperlink().InternalAddress);
        Assert.Equal("/properties/" + path, string.Concat(sheet.Column(4).CellsUsed()
            .Where(c => c.Address.RowNumber >= 5).Select(c => c.GetString())));
        Assert.True(sheet.Row(6).Height < 400);
    }

    [Fact]
    public void ShowsTargetAssertionAndArrayRuleChangesSeparately()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml"));
        string changed = yaml.Replace("rg-data", "rg-new").Replace("管理担当者のタグ", "担当者のタグ");
        var lines = Review(yaml, changed).Lines;
        Assert.Contains(lines, line => line.Area == "追加確認");
        Assert.Contains(lines, line => line.Area == "管理対象");
        string keyed = File.ReadAllText(Sample("keyed-arrays.yaml")).ReplaceLineEndings("\n");
        var plain = keyed.Remove(keyed.IndexOf("    arrayMatching:", StringComparison.Ordinal),
            keyed.IndexOf("    expected:", StringComparison.Ordinal) - keyed.IndexOf("    arrayMatching:", StringComparison.Ordinal));
        Assert.Equal("配列の照合規則", Assert.Single(Review(plain, keyed).Lines).Area);
    }

    [Fact]
    public void NoFallbackOrOverwrite()
    {
        string[] args = ["render", Sample("widgets-retry.yaml"), "--baseline", Sample("widgets.yaml")];
        Run(1, [.. args, "--catalog", Sample("catalogs"), "--strict", "--output", Local("bad.xlsx")]);
        Run(1, [.. args, "--catalog", Sample("catalogs"), "--catalog-version", "missing", "--output", Local("bad.xlsx")]);
        Assert.False(File.Exists(Local("bad.xlsx")));
        string same = Input("old.html", Widgets);
        Run(2, "render", Sample("widgets.yaml"), "--baseline", same, "--format", "html", "--output", same);
        Assert.Equal(Widgets, File.ReadAllText(same));
        string blocked = Input("blocked", "keep");
        Run(2, [.. args, "--output", Path.Combine(blocked, "new.xlsx")]);
        Assert.Equal("keep", File.ReadAllText(blocked));
    }
}
