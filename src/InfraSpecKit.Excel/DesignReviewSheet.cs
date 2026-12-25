using ClosedXML.Excel;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static partial class ExcelRenderer
{
    // Use model identity: two resources can have identical parameter records.
    private sealed class ReviewLinks(IXLWorksheet sheet)
    {
        public IXLWorksheet Sheet => sheet;
        private readonly Dictionary<object, List<(int Number, IXLCell Link)>> entries =
            new(ReferenceEqualityComparer.Instance);

        public void Add(object item, int number, IXLCell link)
        {
            if (!entries.TryGetValue(item, out var list))
                entries[item] = list = [];
            list.Add((number, link));
        }

        public string Caption(object item, string label) => entries.TryGetValue(item, out var list)
            ? $"{label}\n差分 {list[0].Number} へ" : label;

        public void Connect(object item, IXLCell target)
        {
            if (!entries.TryGetValue(item, out var list))
                return;
            foreach (var entry in list)
                SetLink(entry.Link, target);
            SetLink(target, sheet.Cell(list[0].Link.Address.RowNumber, 1));
        }
    }

    private static ReviewLinks WriteChanges(IXLWorksheet sheet, IXLWorksheet overview, Design design, DesignReview review)
    {
        Setup(sheet, 12, 33, 20, 46, 24, 19);
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 4);
        sheet.SheetView.FreezeRows(4);
        Title(sheet, "設計差分　／　" + design.Project, 4);
        Link(sheet.Cell("E1"), overview.Cell("A1"));
        Cell(sheet, 1, 6, design.Environment, bold: true);
        Cell(sheet, 2, 1, review.Summary, 3, true).Style.Fill.BackgroundColor = ValueFill;
        Cell(sheet, 2, 4, review.CatalogSummary, 6, true).Style.Fill.BackgroundColor = Subtle;
        Cell(sheet, 3, 1, "旧版 → 新版　　削除は設計から外れた項目です。構成テストは未実行です。設定表の「差分」から一覧に戻れます。", 6);
        var links = new ReviewLinks(sheet);
        int row = 4;
        Headings(sheet, row++, "No.", "管理対象・論理 ID", "区分・領域", "設計項目・位置", "関連要件 ID", "新版の参照先");
        foreach (var line in review.Lines)
        {
            int first = row;
            var target = Blocks(line.Target + "\n" + line.ResourceId, 2);
            var location = Blocks(line.Location, 4);
            var requirements = Blocks(line.Requirements, 5);
            for (int i = 0; i < Math.Max(target.Count, Math.Max(location.Count, requirements.Count)); i++)
            {
                Cell(sheet, row, 1, i == 0 ? $"{line.Number}" : $"{line.Number} 続", bold: true);
                Cell(sheet, row, 2, target.ElementAtOrDefault(i) ?? target[0]);
                Cell(sheet, row, 3, line.Kind + "\n" + line.Area, bold: true).Style.Fill.BackgroundColor = Subtle;
                Cell(sheet, row, 4, location.ElementAtOrDefault(i) ?? "");
                Cell(sheet, row, 5, requirements.ElementAtOrDefault(i) ?? "");
                if (i > 0)
                    Cell(sheet, row, 6, "続き");
                row++;
            }
            var link = Cell(sheet, first, 6, line.Destination);
            if (line.ResourceIndex is int index)
            {
                var resource = design.Resources[index];
                links.Add(line.ParameterIndex is int p ? resource.Parameters[p] : resource, line.Number, link);
            }
        }

        foreach (var group in review.Catalogs)
        {
            Cell(sheet, row++, 1, $"{group.Heading}　　{group.Identity}", 6, true).Style.Fill.BackgroundColor = Header;
            if (group.Edits.Count == 0)
            {
                Cell(sheet, row++, 1, group.Matched ? "編集候補なし" : "対象のカタログを確認してください", 6);
                continue;
            }
            foreach (var edit in group.Edits)
            {
                var path = Blocks(edit.Path, 4);
                var numbers = Blocks(edit.Changes.Count == 0 ? "変更分以外" : "差分 " + string.Join(", ", edit.Changes), 5);
                for (int i = 0; i < Math.Max(path.Count, numbers.Count); i++)
                {
                    Cell(sheet, row, 1, i == 0 ? edit.Action : edit.Action + "（続き）", 2, true);
                    Cell(sheet, row, 3, path.ElementAtOrDefault(i) ?? "", 4);
                    Cell(sheet, row++, 5, numbers.ElementAtOrDefault(i) ?? "", 6);
                }
            }
        }
        return links;

        List<string> Blocks(string text, int column)
        {
            var parts = new List<string>();
            while (text.Length > 0)
            {
                int length = FirstBlock(text.AsSpan(), (int)(sheet.Column(column).Width - 5) * 5, 5);
                parts.Add(text[..length]);
                text = text[length..];
            }
            return parts;
        }
    }
}
