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
        int detailRow = row + design.ChangeHistory.Count + 2;
        foreach (var change in design.ChangeHistory)
        {
            var date = Cell(sheet, ++row, 1, change.Date, bold: true);
            date.Style.Fill.BackgroundColor = Subtle;
            Cell(sheet, row, 2, change.Revision, bold: true);
            Cell(sheet, row, 3, change.Author);
            string summary = change.Summary.ReplaceLineEndings("\n");
            int length = FirstBlock(summary, 50, 1);
            bool abbreviated = length < summary.Length;
            string preview = abbreviated ? summary[..length].TrimEnd() + "…" : summary;
            Cell(sheet, row, 4, preview);
            if (!abbreviated && change.Details.Length == 0)
            {
                Cell(sheet, row, 5, "—");
                continue;
            }

            Link(sheet.Cell(row, 5), sheet.Cell(detailRow, 1), "詳細へ");
            Cell(sheet, detailRow, 1, change.Date, bold: true);
            Cell(sheet, detailRow, 2, change.Revision, bold: true);
            Cell(sheet, detailRow, 3, preview, 4, true);
            Link(sheet.Cell(detailRow, 5), date, "一覧へ");
            sheet.Range(detailRow, 1, detailRow, 5).Style.Fill.BackgroundColor = Header;
            detailRow++;
            if (abbreviated)
                WriteParagraphs(sheet, ref detailRow, "概要全文", summary);
            WriteParagraphs(sheet, ref detailRow, "変更内容", change.Details.ReplaceLineEndings("\n"));
            sheet.Row(detailRow++).Height = 10;
        }

        sheet.Range(3, 1, row, 5).SetAutoFilter();
        sheet.SheetView.FreezeRows(3);
    }

    private static void WriteParagraphs(IXLWorksheet sheet, ref int row, string label, ReadOnlySpan<char> text)
    {
        while (!text.IsEmpty)
        {
            int length = FirstBlock(text, 320, 6);
            Cell(sheet, row, 1, label, bold: true).Style.Fill.BackgroundColor = Subtle;
            Cell(sheet, row++, 2, text[..length].ToString(), 5);
            text = text[length..];
            label = "続き";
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
