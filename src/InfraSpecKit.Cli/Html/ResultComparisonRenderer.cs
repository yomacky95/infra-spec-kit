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

    internal static void Write(ResultComparison result, Stream stream, ComparisonLabels? labels)
    {
        using var output = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        var groups = result.Changes.ToLookup(c => c.Kind);
        Head(output, "テスト実行結果の比較 | InfraSpecKit", comparison: true);
        output.WriteLine("""
            <body id="top" class="review comparison">
            <header><div class="wrap bar"><b class="brand"><i aria-hidden="true"></i>InfraSpecKit</b>
            <span>構成テスト</span><strong>実行結果の比較</strong></div></header>
            <div class="wrap layout"><nav aria-label="目次"><a href="#top">概要</a>
            """);
        foreach (var (kind, title) in Groups)
            if (groups.Contains(kind))
                output.WriteLine($"<a href=\"#{kind}\">{title} ({groups[kind].Count()})</a>");
        var s = result.Summary;
        output.WriteLine($"""
            </nav><main><section class="intro"><h1>テスト実行結果の比較</h1>
            <p>前回（{H(result.BeforeSource)}）から今回（{H(result.AfterSource)}）への変化　継続合格 {s.UnchangedPasses} 件</p>
            <div class="counts">
            <div>新たな不一致<b>{s.NewFailures}</b></div><div>継続中の不一致<b>{s.ContinuingFailures}</b></div>
            <div>比較不能<b>{s.Incomparable}</b></div><div>解消<b>{s.Resolved}</b></div>
            </div><p class="notice">同じ検査で前回の FAIL が今回 PASS になった場合に解消と数えます。記録が片方だけの検査や未検証の対象は「比較不能」で確認してください。</p></section>
            """);
        if (labels is not null)
            output.WriteLine("<p>設定項目名は今回の設計に対応するカタログから表示しています。判定は前回と今回の記録に基づきます。</p>");
        foreach (var (kind, title) in Groups)
        {
            if (!groups.Contains(kind))
                continue;
            output.WriteLine($"""
                <section id="{kind}"><h2>{title}　{groups[kind].Count()} 件</h2>
                <table><thead><tr><th>論理 ID / 検査項目</th><th>前回</th><th>今回</th>
                """);
            if (kind == "incomparable")
                output.WriteLine("<th>比較できない理由</th>");
            output.WriteLine("</tr></thead><tbody>");
            foreach (var c in groups[kind])
            {
                output.WriteLine($"<tr><td><strong>{H(c.ResourceId ?? "実行全体")}</strong>");
                if (c.AssertionId is not null)
                    output.WriteLine($" 追加確認 {H(c.AssertionId)}");
                var (path, name) = labels?.Resolve(c) ?? (c.Path, null);
                if (name is not null)
                    output.WriteLine($"<br />{H(name)}");
                output.WriteLine($"<code>{H(path)}</code></td><td>{Show(c.Before)}</td><td>{Show(c.After)}</td>");
                if (c.Reason is not null)
                    output.WriteLine($"<td>{Reason(c.Reason)}</td>");
                output.WriteLine("</tr>");
            }
            output.WriteLine("</tbody></table><p><a href=\"#top\">↑ 概要に戻る</a></p></section>");
        }
        output.WriteLine("</main></div></body></html>");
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
