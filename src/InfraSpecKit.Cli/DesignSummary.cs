using System.Text;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli;

internal static class DesignSummary
{
    internal static void Write(IReadOnlyList<DesignDifference> changes, Stream stream)
    {
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        writer.WriteLine($"## 設計差分 {changes.Count}件");
        writer.WriteLine();
        writer.WriteLine("構成テストは未実行です。削除は設計から外れた項目を示します。");
        writer.WriteLine();
        string[] kinds = ["added", "removed", "changed", "typeChanged"];
        writer.WriteLine("| 領域 | " + string.Join(" | ", kinds.Select(DesignReview.KindLabel)) + " | 計 |");
        writer.WriteLine("| --- | ---: | ---: | ---: | ---: | ---: |");
        foreach (string area in new[] { "expected", "resource", "target", "arrayMatching" })
            Row(DesignReview.AreaLabel(area), changes.Where(c => c.Area == area).ToArray());
        Row("合計", changes);
        writer.WriteLine();
        writer.WriteLine("リソースには要件と追加確認を含みます。変更箇所と再確認する範囲は設計書で確認してください。");

        void Row(string label, IReadOnlyList<DesignDifference> items)
        {
            var counts = kinds.Select(kind => items.Count(c => c.Kind == kind));
            writer.WriteLine($"| {label} | {string.Join(" | ", counts)} | {items.Count} |");
        }
    }
}
