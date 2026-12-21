using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using InfraSpecKit.Core;
using InfraSpecKit.Excel;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class ParameterSheetTests
{
    private static DesignResource Widget(int count) =>
        new("widget", "widget-one", "Example/widgets", "widgets", "v1", "", "", "", "", "",
            Enumerable.Range(1, count).Select(i =>
                new DesignParameter("一般", $"/setting{i}", $"/setting{i}", "string", $"v{i}", $"v{i}", "", i)).ToArray());

    private static XLWorkbook Render(DesignResource resource)
    {
        using var stream = new MemoryStream();
        ExcelRenderer.Write(new Design("Example", "Test", "", "example", "rg", [resource]), stream);
        stream.Position = 0;
        using (var package = SpreadsheetDocument.Open(stream, false))
            Assert.Empty(new OpenXmlValidator().Validate(package, TestContext.Current.CancellationToken)
                .Select(error => error.Description));
        stream.Position = 0;
        return new XLWorkbook(stream);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(15, 1)]
    [InlineData(16, 2)]
    [InlineData(44, 3)]
    public void PagesKeepIdentityHeadingsAndEveryValueInOrder(int count, int pages)
    {
        var resource = Widget(count);
        using var book = Render(resource);
        var sheet = book.Worksheet("widgets");
        var setup = sheet.PageSetup;
        Assert.Equal(XLPaperSize.A4Paper, setup.PaperSize);
        Assert.Equal(XLPageOrientation.Landscape, setup.PageOrientation);
        Assert.Equal((1, 1), (setup.PagesWide, setup.PagesTall));
        Assert.Equal((1, 2), (setup.FirstRowToRepeatAtTop, setup.LastRowToRepeatAtTop));
        Assert.Equal(pages, setup.PrintAreas.Count());
        var settings = new List<(string, string)>();
        foreach (var area in setup.PrintAreas)
        {
            Assert.Equal(3, area.ColumnCount());
            Assert.Equal(settings.Count == 0 ? "リソース名" : "リソース名（続き）", area.Cell(1, 1).GetString());
            Assert.Equal(resource.Name, area.Cell(1, 2).GetString());
            Assert.Equal(resource.Id, area.Cell(2, 2).GetString());
            Assert.Equal(XLBorderStyleValues.Medium, area.Cell(1, 1).Style.Border.TopBorder);
            Assert.Equal("設計値", area.Cell(4, 3).GetString());
            Assert.True(area.Cell(4, 3).Style.Font.Bold);
            Assert.True(area.RowCount() > 4);
            settings.AddRange(area.Rows().Skip(4).Select(r => (r.Cell(2).GetString(), r.Cell(3).GetString())));
        }
        Assert.Equal(resource.Parameters.Select(p => (p.Name, p.DisplayValue)), settings);
        Assert.Equal(7, book.Worksheet("設計概要").PageSetup.FirstRowToRepeatAtTop);
        Assert.Equal(3, book.Worksheet("API参照").PageSetup.LastRowToRepeatAtTop);
    }

    [Fact]
    public void LongDesignTextSurvivesWrappingAndPageChanges()
    {
        string text = new string('理', 319) + "📘" + string.Concat(Enumerable.Repeat("\r\n=1+1\n'備考", 24));
        using var book = Render(Widget(3) with { Rationale = text, Notes = text });
        var sheet = book.Worksheet("widgets");
        Assert.True(sheet.PageSetup.PrintAreas.Count() > 2);
        Assert.All(sheet.PageSetup.PrintAreas, area => Assert.Equal("widget-one", area.Cell(1, 2).GetString()));
        foreach (var label in new[] { "設計理由", "備考" })
        {
            var parts = sheet.RowsUsed().Where(r => r.Cell(1).GetString().StartsWith(label, StringComparison.Ordinal)).ToArray();
            Assert.Equal(label, parts[0].Cell(1).GetString());
            Assert.All(parts.Skip(1), r => Assert.Equal(label + "（続き）", r.Cell(1).GetString()));
            Assert.All(parts, r => Assert.True(r.Height < 400));
            Assert.Equal(text.ReplaceLineEndings("\n"), string.Concat(parts.Select(r => r.Cell(2).GetString())));
        }
        Assert.DoesNotContain(sheet.CellsUsed(), c => c.HasFormula);
        Assert.Equal("v3", sheet.LastRowUsed()!.Cell(3).GetString());
    }

    [Fact]
    public void LongArrayRulesRepeatTheirOwnHeadingBeforeSettings()
    {
        var rules = Enumerable.Range(1, 31).Select(i => new DesignArrayRule($"/routes{i}", "name")).ToArray();
        using var book = Render(Widget(2) with { ArrayRules = rules });
        var sheet = book.Worksheet("widgets");
        var paths = new List<string>();
        foreach (var area in sheet.PageSetup.PrintAreas)
        {
            var rows = area.RowsUsed().ToArray();
            var body = rows.Where(r => r.Cell(1).GetString() == "順序不問").ToArray();
            if (body.Length > 0)
            {
                Assert.Equal("配列の照合規則", rows[2].Cell(1).GetString());
                paths.AddRange(body.Select(r => r.Cell(2).GetString()));
            }
            if (rows.Any(r => r.Cell(1).GetString() == "一般"))
                Assert.Contains(rows, r => r.Cell(1).GetString() == "分類");
        }
        Assert.Equal(rules.Select(r => r.Path), paths);
    }
}
