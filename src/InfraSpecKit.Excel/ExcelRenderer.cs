using ClosedXML.Excel;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static class ExcelRenderer
{
    private static readonly XLColor Navy = XLColor.FromHtml("#17324D");
    private static readonly XLColor Teal = XLColor.FromHtml("#096B68");
    private static readonly XLColor Mist = XLColor.FromHtml("#E4F4F0");
    private static readonly XLColor Stripe = XLColor.FromHtml("#F1F5F9");
    private static readonly XLColor Ink = XLColor.FromHtml("#203A50");

    public static void Write(Design design, Stream output)
    {
        using var book = new XLWorkbook();
        book.Properties.Author = "InfraSpecKit";
        book.Style.Font.FontName = "Yu Gothic";
        book.Style.Font.FontSize = 10;
        book.Style.Font.FontColor = Ink;
        var groups = design.Resources.GroupBy(r => r.Type, StringComparer.Ordinal).ToArray();
        Cover(book.AddWorksheet("表紙"), design, groups.Length);
        var index = book.AddWorksheet("リソース一覧");
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "表紙", "リソース一覧", "History" };
        foreach (var group in groups)
        {
            string name = UniqueName(group.Key, used);
            names.Add(group.Key, name);
            var rows = group.SelectMany(r => r.Parameters.Select(p => new[]
            {
                r.Id, r.Name, p.Category, p.Name, p.Path, p.Type, p.Value, r.Rationale, r.Requirements, r.Notes
            }));
            Table(book.AddWorksheet(name), group.Key, $"{design.Project}   /   {design.Environment}   ·   設計パラメーター",
                ["論理 ID", "リソース名", "設定分類", "設定項目", "API パス", "型", "設計値", "設計理由", "関連要件 ID", "備考"],
                [20, 25, 17, 32, 45, 13, 27, 34, 22, 30], rows);
        }
        Table(index, "リソース一覧", $"{design.Project}   /   {design.Environment}   ·   {design.Resources.Count} resources",
            ["論理 ID", "リソース名", "リソース種別", "API 版", "詳細シート", "用途", "カタログ版", "関連要件 ID"],
            [20, 26, 43, 18, 30, 36, 18, 26],
            design.Resources.Select(r => new[]
            {
                r.Id, r.Name, r.Type, r.ApiVersion, names[r.Type], r.Purpose, r.CatalogVersion, r.Requirements
            }));
        book.SaveAs(output);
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

    private static void Cover(IXLWorksheet sheet, Design design, int types)
    {
        sheet.ShowGridLines = false;
        sheet.TabColor = Navy;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 1);
        sheet.Columns(1, 6).Width = 19;
        Banner(sheet, 1, 1, 6, "InfraSpecKit     /     INFRASTRUCTURE DESIGN", Teal, XLColor.White, 11, 28);
        Banner(sheet, 2, 1, 6, "インフラ設計パラメーターシート", Navy, XLColor.White, 21, 56);
        Banner(sheet, 3, 1, 6, design.Project, Navy, XLColor.White, 14, 36);
        string[] labels = ["リソース数", "リソース種別数", "設定項目数"];
        int[] counts = [design.Resources.Count, types, design.Resources.Sum(r => r.Parameters.Count)];
        for (int i = 0; i < labels.Length; i++)
        {
            int start = i * 2 + 1;
            var color = i == 1 ? Stripe : Mist;
            Banner(sheet, 5, start, start + 1, labels[i], color, Teal, 10, 24);
            Banner(sheet, 6, start, start + 1, counts[i].ToString(), color, Navy, 18, 36);
        }
        (string Label, string Value)[] info =
        [
            ("プロジェクト", design.Project), ("環境", design.Environment), ("プロバイダー", design.Provider),
            ("リソースグループ", design.ResourceGroup), ("説明", design.Description)
        ];
        for (int i = 0; i < info.Length; i++)
        {
            Banner(sheet, i + 8, 1, 2, info[i].Label, Teal, XLColor.White, 10, 32);
            Banner(sheet, i + 8, 3, 6, info[i].Value, i % 2 == 0 ? Stripe : XLColor.White, Ink, 11, 32);
        }
        Banner(sheet, 14, 1, 6, "読み方", Navy, XLColor.White, 11, 26);
        Banner(sheet, 15, 1, 6, "リソース一覧の「詳細シート」から種別別の設計値を参照できます。API パスは expected からの相対位置です。", Stripe, Ink, 10, 38);
        Banner(sheet, 16, 1, 6, "設計の正本は YAML です。非表示の値は [MASKED]、空文字列は \"\" と表記しています。", Mist, Teal, 10, 32);
    }

    private static void Table(IXLWorksheet sheet, string title, string subtitle,
        string[] headers, int[] widths, IEnumerable<string[]> rows)
    {
        sheet.ShowGridLines = false;
        sheet.TabColor = Teal;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 4);
        Banner(sheet, 1, 1, headers.Length, title, Navy, XLColor.White, 15, 37);
        Banner(sheet, 2, 1, headers.Length, subtitle, Mist, Teal, 10, 25);
        sheet.Row(3).Height = 7;
        for (int i = 0; i < headers.Length; i++)
        {
            sheet.Column(i + 1).Width = widths[i];
            Put(sheet.Cell(4, i + 1), headers[i]);
        }
        var heading = sheet.Range(4, 1, 4, headers.Length).Style;
        heading.Fill.BackgroundColor = Teal;
        heading.Font.FontColor = XLColor.White;
        heading.Font.Bold = true;
        heading.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Row(4).Height = 29;
        int row = 4;
        foreach (var fields in rows)
        {
            row++;
            int lines = 1;
            for (int col = 0; col < fields.Length; col++)
            {
                string value = fields[col];
                Put(sheet.Cell(row, col + 1), value);
                int width = widths[col] - 3;
                lines = Math.Max(lines, value.Split('\n').Sum(s =>
                    1 + s.Sum(c => c > 127 ? 2 : 1) / width));
            }
            var style = sheet.Range(row, 1, row, headers.Length).Style;
            style.Alignment.WrapText = true;
            style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            style.Alignment.Indent = 1;
            if (row % 2 == 0)
                style.Fill.BackgroundColor = Stripe;
            sheet.Row(row).Height = Math.Min(400, 13 + lines * 17);
        }
        sheet.Range(4, 1, row, headers.Length).SetAutoFilter();
        sheet.SheetView.Freeze(4, 2);
    }

    private static void Banner(IXLWorksheet sheet, int row, int first, int last, string text,
        XLColor background, XLColor foreground, int size, int height)
    {
        var range = sheet.Range(row, first, row, last).Merge();
        Put(range.FirstCell(), text);
        var style = range.Style;
        style.Fill.BackgroundColor = background;
        style.Font.FontColor = foreground;
        style.Font.FontSize = size;
        style.Font.Bold = true;
        style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        style.Alignment.WrapText = true;
        style.Alignment.Indent = 1;
        sheet.Row(row).Height = height;
    }

    private static void Put(IXLCell cell, string text)
    {
        if (text.Length > 32767)
            throw new InvalidDataException("Excel cell length exceeded.");
        // ClosedXML consumes a leading apostrophe as a quote prefix. Preserve literal data.
        cell.Style.NumberFormat.Format = "@";
        cell.SetValue(text.StartsWith('\'') ? "'" + text : text);
    }
}
