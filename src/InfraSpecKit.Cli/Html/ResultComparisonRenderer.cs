using System.Text;
using InfraSpecKit.Core;
using static InfraSpecKit.Cli.Html.HtmlRenderer;

namespace InfraSpecKit.Cli.Html;

internal static class ResultComparisonRenderer
{
    private static readonly (string Kind, string Title)[] Groups =
    [
        ("newFailure", "新たな不一致"), ("continuingFailure", "継続中の不一致"),
        ("incomparable", "比較不能"), ("resolved", "解消"), ("unchangedPass", "継続合格")
    ];

    internal static void Write(IReadOnlyList<ComparisonReview> intervals, Stream stream, ComparisonLabels? labels,
        IReadOnlyList<CheckStatus>? statuses)
    {
        using var output = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        bool history = statuses is not null;
        var heading = history ? "テスト実行履歴" : "テスト実行結果の比較";
        Head(output, $"{heading} | InfraSpecKit", comparison: true);
        output.WriteLine($"""
            <body id="top" tabindex="-1" class="review comparison">
            <header><div class="wrap bar"><b class="brand"><i aria-hidden="true"></i>InfraSpecKit</b>
            <span>構成テスト</span><strong>{heading}</strong></div></header>
            <div class="wrap layout"><nav aria-label="目次"><a href="#top">概要</a>
            """);
        if (history)
        {
            for (int i = 1; i <= intervals.Count; i++)
                output.WriteLine($"<a href=\"#i{i}-summary\">区間 {i} → {i + 1}</a>");
        }
        else
        {
            var groups = intervals[0].Result.Changes.ToLookup(c => c.Kind);
            foreach (var (kind, title) in Groups)
                if (groups.Contains(kind))
                    output.WriteLine($"<a href=\"#{kind}\">{title} ({groups[kind].Count()}行)</a>");
        }
        output.WriteLine($"</nav><main><h1>{heading}</h1>");
        if (statuses is not null)
        {
            output.WriteLine("<p>指定順で隣り合う実行だけを比較します。区間をまたいで解消や再発を判断しないでください。</p><ol class=\"timeline\">");
            foreach (var (i, status) in statuses.Index())
                output.WriteLine($"<li>第{i + 1}回 <b class=\"badge {status}\">{status}</b></li>");
            output.WriteLine("</ol>");
        }
        foreach (var (index, review) in intervals.Index())
            Interval(output, review, labels, history ? index + 1 : 0);
        output.WriteLine("</main></div></body></html>");
    }

    private static void Interval(TextWriter output, ComparisonReview review, ComparisonLabels? labels, int number)
    {
        var prefix = number == 0 ? "" : $"i{number}-";
        var result = review.Result;
        var groups = result.Changes.ToLookup(c => c.Kind);
        var s = result.Summary;
        output.WriteLine($"<section class=\"intro\" id=\"{prefix}summary\" tabindex=\"-1\">");
        if (number != 0)
            output.WriteLine($"<h2>区間 {number} → {number + 1}</h2>");
        output.WriteLine($"""
            <p>前回（{H(result.BeforeSource)}）から今回（{H(result.AfterSource)}）への変化　継続合格 {s.UnchangedPasses} 件</p>
            <div class="counts">
            <div>新たな不一致<b>{s.NewFailures}</b></div><div>継続中の不一致<b>{s.ContinuingFailures}</b></div>
            <div>比較不能（行）<b>{s.Incomparable}</b></div><div>解消<b>{s.Resolved}</b></div>
            </div><p class="notice">同じ検査で前回の FAIL が今回 PASS になった場合に解消と数えます。記録が片方だけの検査や未検証の対象は「比較不能」で確認してください。</p>
            <div class="breakdown"><h3>{review.Counts}{review.Exceptions}</h3>
            <p>{review.Details}</p>
            <p>論理 ID は比較不能の行で識別できたものを各1件と数えます。同じ ID でも検査対象が変わる場合があります。実リソース数・未検証数・障害件数は示しません。</p>
            """);
        if (number != 0)
        {
            output.WriteLine("<ul class=\"jump\" aria-label=\"区間の分類へ\">");
            foreach (var (kind, title) in Groups)
                if (groups.Contains(kind))
                    output.WriteLine($"<li><a href=\"#{prefix}{kind}\">{title} {groups[kind].Count()}行</a></li>");
            output.WriteLine("</ul>");
        }
        if (review.Targets.Count > 0)
        {
            output.WriteLine("<ul class=\"jump\" aria-label=\"比較不能の明細へ\">");
            foreach (var target in review.Targets)
            {
                string label = target.Id switch
                {
                    null => "実行全体",
                    CheckChange.MaskedId => "識別不能",
                    _ => $"ID　{H(target.Id)}"
                };
                output.WriteLine($"<li><a href=\"#{prefix}row-{target.First}\">{label}　{target.Rows}行</a></li>");
            }
            output.WriteLine("</ul>");
        }
        output.WriteLine("</div></section>");
        if (labels is not null)
            output.WriteLine("<p>設定項目名は今回の設計に対応するカタログから表示しています。判定は前回と今回の記録に基づきます。</p>");
        foreach (var (kind, title) in Groups)
        {
            if (!groups.Contains(kind))
                continue;
            var caption = kind == "incomparable" ? review.Counts + review.Exceptions : $"{title}　{groups[kind].Count()} 件";
            output.WriteLine($"""
                <section id="{prefix}{kind}"><h2>{caption}</h2>
                <table><thead><tr><th>論理 ID / 検査項目</th><th>前回</th><th>今回</th>
                """);
            if (kind == "incomparable")
                output.WriteLine("<th>比較できない理由</th>");
            output.WriteLine("</tr></thead><tbody>");
            foreach (var (index, c) in groups[kind].Index())
            {
                var anchor = kind == "incomparable" ? $" id=\"{prefix}row-{index}\" tabindex=\"-1\"" : "";
                output.WriteLine($"<tr{anchor}><td><strong>{H(ComparisonReview.Identifier(c.ResourceId) ?? "実行全体")}</strong>");
                if (c.AssertionId is not null)
                    output.WriteLine($" 追加確認 {H(c.AssertionId)}");
                var (path, name) = labels?.Resolve(c) ?? (c.Path, null);
                if (name is not null)
                    output.WriteLine($"<br />{H(name)}");
                if (c.PreviousPath is { } previous)
                {
                    var old = labels?.Resolve(c with { Path = previous }).Path ?? previous;
                    output.WriteLine($"<code>前回 {H(old)} → 今回</code>");
                }
                output.WriteLine($"<code>{H(path)}</code></td><td>{Show(c.Before)}</td><td>{Show(c.After)}</td>");
                if (c.Reason is not null)
                    output.WriteLine($"<td>{Reason(c.Reason)}</td>");
                output.WriteLine("</tr>");
            }
            output.WriteLine($"</tbody></table><p><a href=\"#{prefix}summary\">↑ 概要に戻る</a></p></section>");
        }
    }

    private static string Show(RecordedOutcome? item) => item is null ? "記録なし"
        : $"<b class=\"badge {item.Status}\">{item.Status}</b><code>{H(item.Reason)}</code>";

    private static string Reason(string reason) => reason switch
    {
        "noPreviousCheck" => "前回の記録なし",
        "noCurrentCheck" => "今回の記録なし",
        "notEvaluated" => "エラーまたは除外",
        "sourceChanged" => "取得方法の変更",
        "targetChanged" => "検査対象の変更",
        "unverifiedBinding" => "両時点の対応表が必要です",
        "definitionChanged" => "設計値の変更",
        "array" => "配列や複数候補を含む検査",
        "protected" => "保護された項目",
        "ambiguous" => "重複した検査",
        _ => throw new InvalidOperationException()
    };
}
