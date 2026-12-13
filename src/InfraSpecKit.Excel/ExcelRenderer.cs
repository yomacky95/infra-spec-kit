using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static partial class ExcelRenderer
{
    // Keep every foreground legible when a previewer drops cell fills.
    private static readonly XLColor Ink = XLColor.FromHtml("#182F4A");
    private static readonly XLColor Accent = XLColor.FromHtml("#12537D");
    private static readonly XLColor Rule = XLColor.FromHtml("#C8D6E4");
    private static readonly XLColor Header = XLColor.FromHtml("#DCEAF6");
    private static readonly XLColor Subtle = XLColor.FromHtml("#F0F5F9");
    private static readonly XLColor ValueFill = XLColor.FromHtml("#E6F5F0");
    private static readonly XLColor ValueInk = XLColor.FromHtml("#075749");

    public static void Write(Design design, Stream output)
    {
        using var book = new XLWorkbook();
        book.Properties.Author = "InfraSpecKit";
        book.Style.Font.FontName = "Yu Gothic";
        book.Style.Font.FontSize = 11;
        book.Style.Font.FontColor = Ink;
        var overview = book.AddWorksheet("設計概要");
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "設計概要", "API参照", "History" };
        IXLWorksheet? history = null;
        if (design.ChangeHistory.Count > 0)
        {
            history = book.AddWorksheet("変更履歴");
            used.Add(history.Name);
            ChangeHistory(history, design, overview);
        }
        IXLWorksheet? management = null, inventory = null;
        var locations = new Dictionary<DesignTarget, IXLCell>();
        if (design.Targets.Count > 0)
        {
            management = book.AddWorksheet("管理対象一覧");
            inventory = book.AddWorksheet("リソース一覧");
            used.Add(management.Name);
            used.Add(inventory.Name);
            Management(management, design, locations, overview, inventory);
        }
        var targets = new Dictionary<string, IXLCell>(StringComparer.Ordinal);
        foreach (var group in design.Resources.GroupBy(r => (r.Target?.Provider, r.Type)))
        {
            var label = group.Select(r => r.TypeLabel).Distinct(StringComparer.Ordinal).ToArray();
            string title = label.Length == 1 ? label[0] : group.Key.Type;
            var sheet = book.AddWorksheet(UniqueName(title, used));
            Details(sheet, title, design, group.ToArray(), targets, locations);
            Link(sheet.Cell("C1"), (inventory ?? overview).Cell("A1"));
        }
        var reference = book.AddWorksheet("API参照");
        if (inventory is null || management is null)
            Overview(overview, design, targets, reference);
        else
        {
            Summary(overview, design, management, inventory, targets, reference);
            Inventory(inventory, design, locations, targets, overview, reference);
        }
        if (history is not null)
        {
            if (inventory is null)
                Link(overview.Cell("E1"), history.Cell("A1"));
            else
            {
                Link(overview.Cell("A9"), history.Cell("A1"));
                Cell(overview, 9, 2, "設計の改訂内容");
                Cell(overview, 9, 3, "変更履歴");
                Cell(overview, 9, 4, "", bold: true).Value = design.ChangeHistory.Count;
            }
        }
        Reference(reference, design, targets, overview);
        foreach (var sheet in targets.Values.Select(c => c.Worksheet).Distinct())
        {
            if (sheet.LastColumnUsed()!.ColumnNumber() == 4)
                Link(sheet.Cell("D1"), reference.Cell("A1"));
        }
        if (inventory is null && design.Resources.Count == 1)
            targets.Values.First().Worksheet.SetTabActive();
        if (output.CanRead && output.CanSeek)
            SaveWorkbook(book, output);
        else
        {
            using var buffer = new MemoryStream();
            SaveWorkbook(book, buffer);
            buffer.WriteTo(output);
        }
    }

    private static void SaveWorkbook(XLWorkbook book, Stream output)
    {
        book.SaveAs(output);
        // ClosedXML 0.105.1 emits applyFill="0" for solid fills. Some readers honor
        // that flag even though desktop Excel shows the color referenced by fillId.
        output.Position = 0;
        using var package = SpreadsheetDocument.Open(output, true);
        var styles = package.WorkbookPart!.WorkbookStylesPart!.Stylesheet;
        foreach (var format in styles.CellFormats!.Elements<CellFormat>())
        {
            if (format.FillId?.Value is > 0)
                format.ApplyFill = true;
        }
    }

    private static string UniqueName(string type, HashSet<string> used)
    {
        string part = type.Split('/')[^1];
        string stem = new string(part.Select(c => char.IsControl(c) || "[]:*?\\'".Contains(c) ? '_' : c).ToArray()).Trim();
        if (stem.Length == 0)
            stem = "Resource";
        for (int n = 1; ; n++)
        {
            string suffix = n == 1 ? "" : $" ({n})";
            int length = Math.Min(31 - suffix.Length, stem.Length);
            if (char.IsHighSurrogate(stem[length - 1]))
                length--;
            string name = stem[..length] + suffix;
            if (used.Add(name))
                return name;
        }
    }

    private static void Overview(IXLWorksheet sheet, Design design,
        Dictionary<string, IXLCell> targets, IXLWorksheet reference)
    {
        Setup(sheet, 28, 29, 40, 22, 19);
        sheet.TabColor = Accent;
        Title(sheet, "インフラ設計概要", 3);
        Link(sheet.Cell("D1"), reference.Cell("A1"));
        Field(sheet, 2, 1, "プロジェクト", design.Project, 3);
        Field(sheet, 2, 4, "対象環境", design.Environment, 5);
        Field(sheet, 3, 1, "リソースグループ", design.ResourceGroup, 3);
        Field(sheet, 3, 4, "クラウド", design.Provider, 5);
        if (design.Description.Length > 0)
            Field(sheet, 4, 1, "説明", design.Description, 5);
        sheet.Row(5).Height = 10;
        Cell(sheet, 6, 1, "リソース一覧", bold: true).Style.Font.FontSize = 13;
        Cell(sheet, 6, 2, "シート名を選んで設定を表示", last: 5);
        Headings(sheet, 7, "リソース名", "詳細シート", "用途", "論理 ID", "設定項目数");
        int row = 7;
        foreach (var r in design.Resources)
        {
            row++;
            var target = targets[r.Id];
            Cell(sheet, row, 1, r.Name, bold: true);
            Link(sheet.Cell(row, 2), target);
            Cell(sheet, row, 3, r.Purpose);
            Cell(sheet, row, 4, r.Id);
            Cell(sheet, row, 5, "").Value = r.Parameters.Count;
        }
        sheet.Range(7, 1, row, 5).SetAutoFilter();
        sheet.SheetView.FreezeRows(7);
    }

    private static void Details(IXLWorksheet sheet, string title, Design design,
        DesignResource[] resources, Dictionary<string, IXLCell> targets, Dictionary<DesignTarget, IXLCell> locations)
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
        int row = 3;
        foreach (var r in resources)
        {
            if (row > 3)
                sheet.Row(row++).Height = 16;
            targets.Add(r.Id, sheet.Cell(row, 1));
            Field(sheet, row, 1, "リソース名", r.Name, explain ? 2 : 3);
            sheet.Cell(row, 2).Style.Font.Bold = true;
            if (explain)
                Field(sheet, row, 3, "論理 ID", r.Id, 4);
            row++;
            if (!explain)
                Field(sheet, row++, 1, "論理 ID", r.Id, last);
            if (r.Target is { } target)
            {
                Field(sheet, row, 1, "管理対象", TargetLabel(target), last);
                SetLink(sheet.Cell(row++, 2), locations[target]);
                foreach (var field in target.Fields)
                    Field(sheet, row++, 1, field.Label, field.Value, last);
            }
            foreach (var (name, value) in new[] { ("用途", r.Purpose), ("設計理由", r.Rationale),
                         ("関連要件 ID", r.Requirements), ("備考", r.Notes) })
                if (value.Length > 0)
                    Field(sheet, row++, 1, name, value, last);

            if (r.ArrayRules.Count > 0)
            {
                sheet.Row(row++).Height = 9;
                Headings(sheet, row, "配列の照合規則", "対象パス");
                Cell(sheet, row++, 3, "照合キー", last, bold: true).Style.Fill.BackgroundColor = Header;
                foreach (var rule in r.ArrayRules)
                {
                    Cell(sheet, row, 1, "順序不問", bold: true);
                    Cell(sheet, row, 2, rule.Path);
                    Cell(sheet, row++, 3, rule.Key, last, bold: true);
                }
                Cell(sheet, row++, 1, "一意の文字列キーで照合します。指定のない配列は順序も検査します。", last);
            }

            sheet.Row(row++).Height = 9;
            Headings(sheet, row++, explain ? ["分類", "設定項目", "設計値", "設定の意味"] : ["分類", "設定項目", "設計値"]);
            string? category = null;
            foreach (var p in r.Parameters)
            {
                var group = Cell(sheet, row, 1, p.Category, bold: true);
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
        }
        // Keep short multi-target tables together on paper, without shrinking long lists.
        if (design.Targets.Count > 0 && sheet.Rows(1, row - 1).Sum(r => r.Height) <= 760)
            sheet.PageSetup.FitToPages(1, 1);
        sheet.SheetView.FreezeRows(1);
    }

    private static void Reference(IXLWorksheet sheet, Design design, Dictionary<string, IXLCell> targets,
        IXLWorksheet overview)
    {
        Setup(sheet, 22, 46, 30, 14, 38, 18, 18);
        sheet.TabColor = XLColor.FromHtml("#63758A");
        Title(sheet, "API 参照", 2);
        Link(sheet.Cell("C1"), overview.Cell("A1"));
        Cell(sheet, 2, 1, "API パスは expected を起点とします。機密値は [MASKED]、空文字列は \"\" で表示します。", last: 7);
        Headings(sheet, 3, "論理 ID", "API パス", "設計値（原文）", "型", "リソース種別", "API 版", "カタログ版");
        int row = 3;
        foreach (var r in design.Resources)
        {
            foreach (var p in r.Parameters)
            {
                row++;
                Link(sheet.Cell(row, 1), targets[r.Id], r.Id);
                Cell(sheet, row, 2, p.Path);
                Cell(sheet, row, 3, p.Value, bold: true);
                Cell(sheet, row, 4, p.Type);
                Cell(sheet, row, 5, r.Type);
                Cell(sheet, row, 6, r.ApiVersion);
                Cell(sheet, row, 7, r.CatalogVersion);
            }
        }
        sheet.Range(3, 1, row, 7).SetAutoFilter();
        sheet.SheetView.FreezeRows(3);
    }

    private static void Setup(IXLWorksheet sheet, params int[] widths)
    {
        sheet.ShowGridLines = false;
        sheet.TabColor = ValueInk;
        sheet.SheetView.ZoomScale = 90;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 1);
        for (int i = 0; i < widths.Length; i++)
            sheet.Column(i + 1).Width = widths[i];
    }

    private static void Title(IXLWorksheet sheet, string text, int last)
    {
        var cell = Cell(sheet, 1, 1, text, last, true);
        cell.Style.Font.FontSize = 16;
        sheet.Row(1).Height = Math.Max(sheet.Row(1).Height, 39);
    }

    private static void Field(IXLWorksheet sheet, int row, int start, string label, string text, int end)
    {
        Cell(sheet, row, start, label, bold: true).Style.Fill.BackgroundColor = Subtle;
        Cell(sheet, row, start + 1, text, end);
    }

    private static void Headings(IXLWorksheet sheet, int row, params string[] labels)
    {
        for (int i = 0; i < labels.Length; i++)
            Cell(sheet, row, i + 1, labels[i], bold: true).Style.Fill.BackgroundColor = Header;
        sheet.Row(row).Height = Math.Max(29, sheet.Row(row).Height);
    }

    private static void Link(IXLCell cell, IXLCell target, string? text = null)
    {
        Cell(cell.Worksheet, cell.Address.RowNumber, cell.Address.ColumnNumber, text ?? target.Worksheet.Name);
        SetLink(cell, target);
    }

    private static void SetLink(IXLCell cell, IXLCell target)
    {
        cell.SetHyperlink(new XLHyperlink(target));
        cell.Style.Font.FontColor = Accent;
        cell.Style.Font.Underline = XLFontUnderlineValues.Single;
    }

    private static IXLCell Cell(IXLWorksheet sheet, int row, int column, string text, int last = 0, bool bold = false)
    {
        if (text.Length > 32767)
            throw new InvalidDataException("Excel cell length exceeded.");
        last = Math.Max(column, last);
        var range = sheet.Range(row, column, row, last);
        if (last != column)
            range.Merge();
        var cell = range.FirstCell();
        // ClosedXML consumes a leading apostrophe as a quote prefix. Preserve literal data.
        cell.SetValue(text.StartsWith('\'') ? "'" + text : text);
        var style = range.Style;
        style.Alignment.WrapText = true;
        style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        style.Alignment.Indent = 1;
        style.Font.Bold = bold;
        style.Font.FontColor = Ink;
        style.Border.BottomBorder = XLBorderStyleValues.Thin;
        style.Border.BottomBorderColor = XLColor.FromHtml("#DCE5ED");
        int width = (int)sheet.Columns(column, last).Sum(c => c.Width) - 4;
        int lines = text.Split('\n').Sum(s => 1 + s.Sum(c => c > 127 ? 2 : 1) / width);
        sheet.Row(row).Height = Math.Max(sheet.Row(row).Height, Math.Min(400, 10 + lines * 18));
        return cell;
    }
}
