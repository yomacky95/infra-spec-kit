using ClosedXML.Excel;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static partial class ExcelRenderer
{
    private const int SectionGap = 9;

    private static void Details(IXLWorksheet sheet, string title, Design design,
        DesignResource[] resources, Dictionary<string, IXLCell> targets, Dictionary<DesignTarget, IXLCell> locations, ReviewLinks? links)
    {
        bool explain = resources.Any(r => r.Parameters.Any(p => p.Description.Length > 0));
        int last = explain ? 4 : 3;
        Setup(sheet, explain ? [21, 36, 32, 48] : [24, 50, 43]);
        Title(sheet, title, 2);
        if (explain)
        {
            Field(sheet, 2, 1, "プロジェクト", design.Project, 2);
            Field(sheet, 2, 3, "対象環境", design.Environment, 4);
        }
        else
            Field(sheet, 2, 1, "プロジェクト・環境", design.Project + "  /  " + design.Environment, last);

        // Repeating the first resource as a sheet-wide print title would mislabel every later one.
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 2);
        sheet.PageSetup.FitToPages(1, 1);
        sheet.SheetView.FreezeRows(2);
        int row = 3;
        foreach (var resource in resources)
        {
            if (row > 3)
                sheet.Row(row++).Height = 16;
            targets.Add(resource.Id, sheet.Cell(row, 1));
            row = WriteResource(sheet, row, last, resource, locations, links);
        }
    }

    private static int WriteResource(IXLWorksheet sheet, int row, int last, DesignResource resource,
        Dictionary<DesignTarget, IXLCell> locations, ReviewLinks? links)
    {
        bool explain = last == 4;
        int start = row;
        int firstContent = WriteIdentity(false);
        if (resource.Target is { } target)
        {
            foreach (var field in target.Fields)
                WriteField(field.Label, field.Value);
        }
        WriteField("用途", resource.Purpose);
        WriteField("設計理由", resource.Rationale);
        WriteField("関連要件 ID", resource.Requirements);
        WriteField("備考", resource.Notes);

        bool firstRule = true;
        foreach (var rule in resource.ArrayRules)
        {
            double height = Math.Max(TextHeight(sheet, 2, 2, rule.Path), TextHeight(sheet, 3, last, rule.Key));
            if (NeedsHeading(height, firstRule))
            {
                Headings(sheet, row, "配列の照合規則", "対象パス");
                Heading(Cell(sheet, row++, 3, "照合キー", last, bold: true));
                firstRule = false;
            }
            Cell(sheet, row, 1, "順序不問", bold: true);
            Cell(sheet, row, 2, rule.Path);
            Cell(sheet, row++, 3, rule.Key, last, bold: true);
        }
        if (resource.ArrayRules.Count > 0)
            Cell(sheet, row++, 1, "一意の文字列キーで照合します。指定のない配列は順序も検査します。", last);

        string? category = null;
        foreach (var p in resource.Parameters)
        {
            string caption = links?.Caption(p, p.Category) ?? p.Category;
            double height = Math.Max(TextHeight(sheet, 1, 1, caption), TextHeight(sheet, 2, 2, p.Name));
            height = Math.Max(height, TextHeight(sheet, 3, 3, p.DisplayValue));
            if (explain)
                height = Math.Max(height, TextHeight(sheet, 4, 4, p.Description));
            if (NeedsHeading(height, category is null))
            {
                Headings(sheet, row++, explain ? ["分類", "設定項目", "設計値", "設定の意味"] : ["分類", "設定項目", "設計値"]);
                category = null;
            }
            var group = Cell(sheet, row, 1, caption, bold: true);
            links?.Connect(p, group);
            group.Style.Fill.BackgroundColor = Subtle;
            group.Style.Font.FontColor = Accent;
            Cell(sheet, row, 2, p.Name);
            var value = Cell(sheet, row, 3, p.DisplayValue, bold: true);
            value.Style.Fill.BackgroundColor = ValueFill;
            value.Style.Font.FontColor = ValueInk;
            if (explain)
                Cell(sheet, row, 4, p.Description);
            if (category is not null && category != p.Category)
            {
                var border = sheet.Range(row, 1, row, last).Style.Border;
                border.TopBorder = XLBorderStyleValues.Thin;
                border.TopBorderColor = Rule;
            }
            category = p.Category;
            row++;
        }
        sheet.PageSetup.PrintAreas.Add(start, 1, row - 1, last);
        return row;

        int WriteIdentity(bool continued)
        {
            string label = continued ? "リソース名（続き）" : links?.Caption(resource, "リソース名") ?? "リソース名";
            Field(sheet, row, 1, label, resource.Name, explain ? 2 : 3);
            if (!continued)
                links?.Connect(resource, sheet.Cell(row, 1));
            sheet.Cell(row, 2).Style.Font.Bold = true;
            if (explain)
                Field(sheet, row, 3, "論理 ID", resource.Id, 4);
            var band = sheet.Range(row, 1, row, last).Style;
            band.Fill.BackgroundColor = Header;
            band.Border.TopBorder = XLBorderStyleValues.Medium;
            band.Border.TopBorderColor = Accent;
            row++;
            if (!explain)
                Field(sheet, row++, 1, "論理 ID", resource.Id, last);
            if (resource.Target is { } scope)
            {
                Field(sheet, row, 1, "管理対象", TargetLabel(scope), last);
                SetLink(sheet.Cell(row++, 2), locations[scope]);
            }
            return row;
        }

        bool NeedsHeading(double height, bool first)
        {
            // Reserve the first data row along with its heading to avoid an orphan heading.
            bool newPage = ContinueIfNeeded(height + (first ? SectionGap + HeadingHeight : 0));
            if (!first && !newPage)
                return false;
            sheet.Row(row++).Height = SectionGap;
            return true;
        }

        bool ContinueIfNeeded(double required)
        {
            if (row == firstContent || sheet.Rows(start, row - 1).Sum(r => r.Height) + required <= PageBodyHeight)
                return false;

            sheet.PageSetup.PrintAreas.Add(start, 1, row - 1, last);
            sheet.Row(row++).Height = 16;
            start = row;
            firstContent = WriteIdentity(true);
            return true;
        }

        void WriteField(string label, string text)
        {
            bool continued = false;
            foreach (string part in Paragraphs(text))
            {
                string caption = continued ? label + "（続き）" : label;
                ContinueIfNeeded(Math.Max(TextHeight(sheet, 1, 1, caption), TextHeight(sheet, 2, last, part)));
                Field(sheet, row++, 1, caption, part, last);
                continued = true;
            }
        }
    }
}
