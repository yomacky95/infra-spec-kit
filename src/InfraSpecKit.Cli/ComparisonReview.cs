using System.Text;
using InfraSpecKit.Cli.Html;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli;

// Group only the already redacted, incomparable rows. Indexes are local to that section.
internal sealed class ComparisonReview(ResultComparison result)
{
    internal sealed record Target(string? Id, int First, int Rows);

    internal ResultComparison Result => result;
    internal IReadOnlyList<Target> Targets { get; } = result.Changes.Where(c => c.Kind == "incomparable")
        .Index().GroupBy(x => Identifier(x.Item.ResourceId), StringComparer.Ordinal)
        .Select(g => new Target(g.Key, g.First().Index, g.Count())).ToArray();
    internal int Ids => Targets.Count(t => t.Id is not (null or CheckChange.MaskedId));
    internal int Global => Targets.FirstOrDefault(t => t.Id is null)?.Rows ?? 0;
    internal int Hidden => Targets.FirstOrDefault(t => t.Id == CheckChange.MaskedId)?.Rows ?? 0;
    internal string Counts => $"比較不能 {result.Summary.Incomparable}行・論理 ID {Ids}件";
    internal string Exceptions => (Global == 0 ? "" : $"　実行全体 {Global}行") +
        (Hidden == 0 ? "" : $"　識別不能 {Hidden}行");
    internal string Details => $"除外 {Count(CheckStatus.SKIP)}　ERROR {Count(CheckStatus.ERROR)}　設計値の変更 {result.Changes.Count(c => c.Reason == "definitionChanged")}行";
    private string Count(CheckStatus status) =>
        $"{result.Changes.Count(c => c.Before?.Status == status)} → {result.Changes.Count(c => c.After?.Status == status)}";

    internal static string? Identifier(string? id) => id is null ? null :
        string.IsNullOrWhiteSpace(id) ? CheckChange.MaskedId : id;

    internal int ExitCode => result.Changes.Any(c => c.Before?.Status == CheckStatus.ERROR || c.After?.Status == CheckStatus.ERROR)
        ? 2 : result.Summary is { NewFailures: 0, ContinuingFailures: 0, Incomparable: 0 } ? 0 : 1;

    // The opt-in format carries both pointers. No internal match identity is serializable.
    internal object Project(bool keyed) => !keyed ? result : new
    {
        result.BeforeSource,
        result.AfterSource,
        result.Summary,
        Changes = result.Changes.Select(c => new
        {
            c.Kind,
            c.ResourceId,
            BeforePath = c.Before is null ? null : c.PreviousPath ?? c.Path,
            AfterPath = c.After is null ? null : c.Path,
            c.AssertionId,
            c.Before,
            c.After,
            c.Reason
        })
    };

    internal static void SaveReports(IReadOnlyList<ComparisonReview> intervals, string? html, string? markdown,
        ComparisonLabels? labels = null, IReadOnlyList<CheckStatus>? statuses = null)
    {
        if (markdown is not null)
            LocalFiles.CheckDestination(markdown, ".md");
        if (html is not null)
        {
            LocalFiles.CheckDestination(html, ".html");
            LocalFiles.Save(html, stream => ResultComparisonRenderer.Write(intervals, stream, labels, statuses));
        }
        if (markdown is null)
            return;
        try
        {
            LocalFiles.Save(markdown, stream => WriteMarkdown(intervals, stream));
        }
        catch
        {
            if (html is not null)
                File.Delete(html);
            throw;
        }
    }

    private static void WriteMarkdown(IReadOnlyList<ComparisonReview> intervals, Stream stream)
    {
        using var output = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        output.WriteLine("## 構成テストの比較\n");
        output.WriteLine("| 区間 | 新規不一致 | 継続不一致 | 解消 | 継続合格 | 比較不能の内訳 | 前回 → 今回と設計変更 |");
        output.WriteLine("| --- | ---: | ---: | ---: | ---: | --- | --- |");
        foreach (var (index, review) in intervals.Index())
        {
            var s = review.Result.Summary;
            output.WriteLine($"| {index + 1} → {index + 2} | {s.NewFailures} | {s.ContinuingFailures} | {s.Resolved} | {s.UnchangedPasses} | {review.Counts}{review.Exceptions} | {review.Details} |");
        }
        output.WriteLine("\n比較不能は未解決です。除外・記録なし・設計変更の理由を明細で確認してください。論理 ID は区間内で識別できたものだけを数えます。");
        if (intervals.Any(i => i.ExitCode == 2))
            output.WriteLine("\n**ERROR を含む結果です。** 入力と取得状況を確認し、再実行してください。");
    }
}
