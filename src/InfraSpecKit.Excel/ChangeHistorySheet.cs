using ClosedXML.Excel;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static partial class ExcelRenderer
{
    private static void ChangeHistory(IXLWorksheet sheet, Design design, IXLWorksheet overview)
    {
        Setup(sheet, 20, 16, 23, 60, 17);
        Title(sheet, "変更履歴", 2);
        Link(sheet.Cell("E1"), overview.Cell("A1"));
        Cell(sheet, 2, 1, $"{design.Project}  /  {design.Environment}　　{design.ChangeHistory.Count} 件", 5);
        Headings(sheet, 3, "変更日", "版", "変更者", "変更概要", "詳細");
        int row = 3;
        var entries = new List<(int Row, DesignChange Change, string Preview, string Full)>();
        foreach (var change in design.ChangeHistory)
        {
            Cell(sheet, ++row, 1, change.Date, bold: true).Style.Fill.BackgroundColor = Subtle;
            Cell(sheet, row, 2, change.Revision, bold: true);
            Cell(sheet, row, 3, change.Author);
            string summary = change.Summary.ReplaceLineEndings("\n");
            int length = FirstBlock(summary, 50, 1);
            bool abbreviated = length < summary.Length;
            string preview = abbreviated ? summary[..length].TrimEnd() + "…" : summary;
            Cell(sheet, row, 4, preview);
            if (abbreviated || change.Details.Length > 0)
                entries.Add((row, change, preview, abbreviated ? summary : ""));
            else
                Cell(sheet, row, 5, "—");
        }

        sheet.Range(3, 1, row, 5).SetAutoFilter();
        sheet.SheetView.FreezeRows(3);
        if (entries.Count == 0)
        {
            sheet.PageSetup.SetRowsToRepeatAtTop(1, 3);
            return;
        }

        // Keep the filter range contiguous. A long index can span several printed pages.
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 2);
        int start = 3;
        double height = sheet.Rows(start, row).Sum(r => r.Height);
        if (height <= PageBodyHeight)
            sheet.PageSetup.FitToPages(1, 1);
        int detailRow = row + 2;
        foreach (var (index, change, preview, full) in entries)
        {
            var date = sheet.Cell(index, 1);
            string number = $"詳細 {index - 3}";
            string revision = change.Revision.Length > 0 ? "版 " + change.Revision : change.Date;
            bool first = true;
            WriteParagraphs("概要全文", full);
            WriteParagraphs("変更内容", change.Details);
            sheet.Row(detailRow++).Height = 10;

            void WriteParagraphs(string label, string text)
            {
                bool continued = false;
                foreach (string part in Paragraphs(text))
                {
                    string caption = (continued ? label + "（続き）" : label) + $"\n{number}\n{revision}";
                    double required = Math.Max(TextHeight(sheet, 1, 1, caption), TextHeight(sheet, 2, 5, part));
                    if (first)
                    {
                        double heading = Math.Max(TextHeight(sheet, 2, 2, change.Revision), TextHeight(sheet, 3, 4, preview));
                        required += Math.Max(heading, TextHeight(sheet, 5, 5, number + " 一覧へ"));
                        height += sheet.Row(detailRow - 1).Height;
                    }
                    if (height + required > PageBodyHeight)
                    {
                        // Excel can coalesce adjacent print areas after a formatting change.
                        if (!first)
                            sheet.Row(detailRow++).Height = 10;
                        sheet.PageSetup.PrintAreas.Add(start, 1, detailRow - 2, 5);
                        start = detailRow;
                        height = 0;
                    }
                    if (first)
                    {
                        Link(sheet.Cell(index, 5), sheet.Cell(detailRow, 1), number);
                        Cell(sheet, detailRow, 1, change.Date, bold: true);
                        Cell(sheet, detailRow, 2, change.Revision, bold: true);
                        Cell(sheet, detailRow, 3, preview, 4, true);
                        Link(sheet.Cell(detailRow, 5), date, number + " 一覧へ");
                        sheet.Range(detailRow, 1, detailRow, 5).Style.Fill.BackgroundColor = Header;
                        detailRow++;
                        first = false;
                    }
                    var source = Cell(sheet, detailRow, 1, caption, bold: true);
                    source.Style.Fill.BackgroundColor = Subtle;
                    SetLink(source, date);
                    Cell(sheet, detailRow++, 2, part, 5);
                    height += required;
                    continued = true;
                }
            }
        }
        sheet.PageSetup.PrintAreas.Add(start, 1, detailRow - 2, 5);
    }

    private static IEnumerable<string> Paragraphs(string text)
    {
        string normalized = text.ReplaceLineEndings("\n");
        int offset = 0;
        while (offset < normalized.Length)
        {
            int length = FirstBlock(normalized.AsSpan(offset), 320, 6);
            yield return normalized.Substring(offset, length);
            offset += length;
        }
    }

    // Bound both wrapped text and explicit lines well below Excel's maximum row height.
    private static int FirstBlock(ReadOnlySpan<char> text, int maxChars, int maxLines)
    {
        int length = Math.Min(maxChars, text.Length);
        int boundary = 0;
        for (int i = 0; i < length; i++)
        {
            if (text[i] == '\n' && --maxLines == 0)
                return i + 1;
            if (text[i] is '\n' or '。' or '！' or '？' or ' ')
                boundary = i + 1;
        }
        if (length == text.Length)
            return length;
        if (boundary >= length / 2)
            return boundary;
        return char.IsHighSurrogate(text[length - 1]) ? length - 1 : length;
    }
}
