using ClosedXML.Excel;
using InfraSpecKit.Core;

namespace InfraSpecKit.Excel;

public static partial class ExcelRenderer
{
    private static string TargetLabel(DesignTarget target) => $"{target.Name}  ({target.Id})";

    private static void Summary(IXLWorksheet sheet, Design design, IXLWorksheet management, IXLWorksheet inventory,
        Dictionary<string, IXLCell> targets, IXLWorksheet reference)
    {
        Setup(sheet, 28, 38, 30, 25);
        Title(sheet, "インフラ設計概要", 3);
        Link(sheet.Cell("D1"), reference.Cell("A1"));
        Field(sheet, 2, 1, "プロジェクト", design.Project, 2);
        Field(sheet, 2, 3, "対象環境", design.Environment, 4);
        Field(sheet, 3, 1, "クラウド", string.Join(" / ", design.Targets.Select(t => t.ProviderName).Distinct()), 4);
        if (design.Description.Length > 0)
            Field(sheet, 4, 1, "説明", design.Description, 4);
        sheet.Row(5).Height = 10;
        Headings(sheet, 6, "目次", "確認できる内容", "集計項目", "件数");
        Link(sheet.Cell("A7"), management.Cell("A1"));
        Cell(sheet, 7, 2, "所属と管理範囲");
        Link(sheet.Cell("A8"), inventory.Cell("A1"));
        Cell(sheet, 8, 2, "用途とリソース別の設定表");
        Cell(sheet, 7, 3, "管理対象");
        Cell(sheet, 7, 4, "", bold: true).Value = design.Targets.Count;
        Cell(sheet, 8, 3, "リソース");
        Cell(sheet, 8, 4, "", bold: true).Value = design.Resources.Count;
        sheet.Row(9).Height = 10;
        Headings(sheet, 10, "種別ごとの設定表", "プロバイダー", "管理対象数", "リソース数");
        int row = 10;
        foreach (var group in design.Resources.GroupBy(r => targets[r.Id].Worksheet))
        {
            Link(sheet.Cell(++row, 1), group.Key.Cell("A1"));
            Cell(sheet, row, 2, group.First().Target!.ProviderName);
            Cell(sheet, row, 3, "").Value = group.Select(r => r.Target).Distinct().Count();
            Cell(sheet, row, 4, "").Value = group.Count();
        }
        sheet.SheetView.FreezeRows(1);
    }

    private static void Management(IXLWorksheet sheet, Design design, Dictionary<DesignTarget, IXLCell> locations,
        IXLWorksheet overview, IXLWorksheet inventory)
    {
        var groups = design.Targets.GroupBy(t => t.Provider).Select(g => new
        {
            Targets = g,
            Labels = g.SelectMany(t => t.Fields).OrderBy(f => f.Order).Select(f => f.Label).Distinct().ToArray()
        }).ToArray();
        int columns = Math.Max(4, 3 + groups.Max(g => g.Labels.Length));
        Setup(sheet, [30, 21, .. Enumerable.Repeat(29, columns - 3), 18]);
        Title(sheet, "管理対象一覧", 2);
        Link(sheet.Cell("C1"), overview.Cell("A1"));
        Link(sheet.Cell("D1"), inventory.Cell("A1"));
        var counts = design.Resources.CountBy(r => r.Target!).ToDictionary();
        int row = 1;
        foreach (var group in groups)
        {
            Cell(sheet, ++row, 1, group.Targets.First().ProviderName, columns, true).Style.Font.FontSize = 13;
            Headings(sheet, ++row, ["管理対象名", "管理対象 ID", .. group.Labels, "リソース数"]);
            foreach (var target in group.Targets)
            {
                locations.Add(target, Cell(sheet, ++row, 1, target.Name, bold: true));
                Cell(sheet, row, 2, target.Id);
                int column = 3;
                foreach (string label in group.Labels)
                {
                    string value = target.Fields.FirstOrDefault(f => f.Label == label)?.Value ?? "—";
                    Cell(sheet, row, column++, value);
                }
                Cell(sheet, row, column, "").Value = counts.GetValueOrDefault(target);
            }
            sheet.Row(++row).Height = 10;
        }
        sheet.SheetView.FreezeRows(1);
    }

    private static void Inventory(IXLWorksheet sheet, Design design, Dictionary<DesignTarget, IXLCell> locations,
        Dictionary<string, IXLCell> targets, IXLWorksheet overview, IXLWorksheet reference)
    {
        Setup(sheet, 25, 27, 32, 34, 22);
        Title(sheet, "リソース一覧", 2);
        Link(sheet.Cell("C1"), overview.Cell("A1"));
        Link(sheet.Cell("D1"), reference.Cell("A1"));
        Cell(sheet, 2, 1, "「種別」から設定表へ、「管理対象」から所属先へ移動できます。", 5);
        Headings(sheet, 3, "リソース名", "種別", "管理対象", "用途", "論理 ID");
        int row = 3;
        foreach (var resource in design.Resources)
        {
            var target = resource.Target!;
            Cell(sheet, ++row, 1, resource.Name, bold: true);
            Link(sheet.Cell(row, 2), targets[resource.Id]);
            Link(sheet.Cell(row, 3), locations[target], TargetLabel(target));
            Cell(sheet, row, 4, resource.Purpose);
            Cell(sheet, row, 5, resource.Id);
        }
        sheet.Range(3, 1, row, 5).SetAutoFilter();
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 3);
        sheet.SheetView.FreezeRows(3);
    }
}
