using System.Text;
using InfraSpecKit.Core;
using static InfraSpecKit.Cli.Html.HtmlRenderer;

namespace InfraSpecKit.Cli.Html;

internal sealed record ReviewDocument(string Source, ReviewPlan Design, ComparisonResult? Result);

internal static class ReviewRenderer
{
    public static void Write(ReviewDocument review, Stream stream)
    {
        using var output = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        var (source, design, result) = review;
        string title = result is null ? "設計変更レビュー" : "構成テスト報告書";
        string mode = source switch { "azure" => "Azure 実測", "snapshot" => "保存 JSON", _ => "設計比較のみ" };
        var index = design.Resources.Index().ToDictionary(x => x.Item.ResourceId, x => x.Index, StringComparer.Ordinal);
        var checks = (result?.Checks ?? []).Index().ToLookup(x => x.Item.ResourceId);
        var alerts = (result?.Checks ?? []).Index().Where(x => x.Item.Status != CheckStatus.PASS).ToArray();
        Head(output, $"{title} | InfraSpecKit");
        output.WriteLine($"""
            <body id="top" class="review">
            <header><div class="wrap bar"><b class="brand"><i aria-hidden="true"></i>InfraSpecKit</b>
            <span>{title}</span><strong>{mode}</strong></div></header>
            <div class="wrap layout"><nav aria-label="目次"><a href="#top">概要</a>
            """);
        if (alerts.Length > 0)
            output.WriteLine($"<a href=\"#alerts\">要確認 ({alerts.Length})</a>");
        if (design.Changes is { } changes)
            output.WriteLine($"<a href=\"#changes\">設計差分 ({changes.Count})</a>");
        output.WriteLine("<h2>リソース別の詳細</h2>");
        foreach (var (i, resource) in design.Resources.Index())
            output.WriteLine($"<a href=\"#r{i}\"><small>{i + 1:D2}</small>{H(resource.ResourceId)}</a>");
        output.WriteLine("</nav><main><section class=\"intro\">");
        if (result is not null)
        {
            var counts = result.Summary;
            string message = result.Status switch
            {
                CheckStatus.PASS => "すべての検査に合格しました",
                CheckStatus.FAIL => "設計との不一致があります",
                CheckStatus.SKIP => "未検証の対象があります",
                _ => "検査を完了できませんでした"
            };
            output.WriteLine($"""
                <h1>{Badge(result.Status)} {message}</h1>
                <p>対象 {design.Resources.Count(r => r.Requirements is not null)} リソース　判定 {result.Checks.Count} 件</p>
                <div class="counts">
                <div>合格 {Badge(CheckStatus.PASS)}<b>{counts.Pass}</b></div>
                <div>不一致 {Badge(CheckStatus.FAIL)}<b>{counts.Fail}</b></div>
                <div>エラー {Badge(CheckStatus.ERROR)}<b>{counts.Error}</b></div>
                <div>未検証 {Badge(CheckStatus.SKIP)}<b>{counts.Skip}</b></div>
                </div>
                """);
        }
        else
            output.WriteLine("<h1>設計変更レビュー</h1><p>新旧の YAML を比較しました。構成テストは実行していません。</p>");
        output.WriteLine("<p class=\"notice\">設定値と応答本文は記載していません。要件 ID はリソースに関連する要件を示し、要件全体の合否は判定しません。</p></section>");

        if (alerts.Length > 0)
        {
            output.WriteLine("<section id=\"alerts\"><h2>要確認</h2><p>論理 ID を選ぶと該当する判定に移動します。</p><table><caption>不一致・エラー・未検証</caption><thead><tr><th>判定</th><th>論理 ID / 設計項目</th><th>要件 ID</th><th>理由</th></tr></thead><tbody>");
            foreach (var (i, item) in alerts)
            {
                var resource = item.ResourceId is null ? null : design.Resources[index[item.ResourceId]];
                string link = resource is null ? "" : $"<div><a href=\"#c{i}\">{H(resource.ResourceId)}</a></div>";
                output.WriteLine($"<tr><td>{Badge(item.Status)}</td><td>{link}{ItemLabel(item, resource)}</td><td>{Ids(resource?.Requirements)}</td><td>{Reason(item)}</td></tr>");
            }
            output.WriteLine("</tbody></table></section>");
        }
        if (design.Changes is { } differences)
        {
            output.WriteLine($"<section id=\"changes\"><h2>設計差分　{differences.Count} 件</h2>");
            if (differences.Count == 0)
                output.WriteLine("<p>リソースの設計に変更はありません。</p>");
            else
            {
                if (differences.Any(c => c.Area == "arrayMatching" || (c.Kind == "removed" && c.Area == "expected")))
                    output.WriteLine("<p class=\"notice\">削除は旧版のパス、追加・変更は新版のパスで表示します。</p>");
                output.WriteLine("<table><caption>旧版から新版への変更</caption><thead><tr><th>変更区分</th><th>リソース / パス</th><th>旧要件 ID</th><th>新要件 ID</th></tr></thead><tbody>");
                foreach (var change in differences)
                {
                    int i = index[change.ResourceId];
                    var resource = design.Resources[i];
                    string kind = change.Kind switch { "added" => "追加", "removed" => "削除", "typeChanged" => "型変更", _ => "変更" };
                    string area = change.Area switch
                    {
                        "expected" => "設計値",
                        "target" => "管理対象",
                        "arrayMatching" => "配列の照合規則",
                        _ => "リソース"
                    };
                    output.WriteLine($"<tr><td><strong>{kind}</strong></td><td><a href=\"#r{i}\">{H(change.ResourceId)}</a><code>{area} {H(change.Path)}</code></td><td>{Ids(resource.PreviousRequirements)}</td><td>{Ids(resource.Requirements)}</td></tr>");
                }
                output.WriteLine("</tbody></table>");
            }
            output.WriteLine("</section>");
        }
        foreach (var (i, resource) in design.Resources.Index())
        {
            string id = resource.ResourceId;
            output.WriteLine($"<section id=\"r{i}\"><div class=\"heading\"><span>{i + 1:D2}</span><h2>{H(id)}</h2></div>");
            if (design.Changes is not null)
                output.WriteLine($"<p>旧要件 ID　{Ids(resource.PreviousRequirements)}</p>");
            output.WriteLine($"<p>要件 ID　{Ids(resource.Requirements)}</p>");
            if (resource.Requirements is null)
                output.WriteLine("<p>旧版から削除されたリソースです。</p>");
            else if (checks.Contains(id))
            {
                output.WriteLine("<table><caption>判定の詳細</caption><thead><tr><th>判定</th><th>設計項目 / パス</th><th>理由コード</th><th>確認結果</th></tr></thead><tbody>");
                foreach (var (j, item) in checks[id])
                    output.WriteLine($"<tr id=\"c{j}\"><td>{Badge(item.Status)}</td><td>{ItemLabel(item, resource)}</td><td><code>{H(item.Reason)}</code></td><td>{Reason(item)}</td></tr>");
                output.WriteLine("</tbody></table>");
                if (checks[id].Any(x => x.Item.Status != CheckStatus.PASS))
                    output.WriteLine("<p><a href=\"#alerts\">↑ 要確認に戻る</a></p>");
            }
            else if (result is not null)
                output.WriteLine("<p>実行全体のエラーにより個別の判定はありません。</p>");
            output.WriteLine("</section>");
        }
        output.WriteLine("<footer><a href=\"#top\">概要に戻る ↑</a></footer></main></div></body></html>");
    }

    private static string Badge(CheckStatus status) => $"<b class=\"badge {status}\">{status}</b>";

    private static string Ids(IReadOnlyList<string>? ids) => ids is null ? "対象外" :
        ids.Count == 0 ? "指定なし" : H(string.Join(", ", ids));

    private static string ItemLabel(ConfigurationCheck check, ReviewResource? resource)
    {
        if (resource is null)
            return "実行全体";
        string path = check.Path.Length == 0 ? "" : $"<code>{H(check.Path)}</code>";
        if (check.AssertionId is not null)
            return $"<strong>追加確認 {H(check.AssertionId)}</strong>{path}";
        if (path.Length == 0)
            return "リソース全体";
        return resource.DisplayName(check.Path) is { } name ? $"<strong>{H(name)}</strong>{path}" : path;
    }

    private static string Reason(ConfigurationCheck check) => check.Reason switch
    {
        "match" => "設計に一致しました",
        "exists" => "対象の項目が存在します",
        "notFound" => "追加確認の式に一致する項目がありません",
        "missingProperty" => "設計にある項目が見つかりません",
        "typeMismatch" => "データ型が異なります",
        "valueMismatch" => "設定値が設計と異なります",
        "lengthMismatch" => "配列の要素数が異なります",
        "missingArrayItem" => "設計にある要素が実測配列にありません",
        "unexpectedArrayItem" => "実測配列に設計外の要素があります",
        "invalidArrayKey" => "実測配列の照合キーがないか、空白以外を含む文字列ではありません",
        "duplicateArrayKey" => "実測配列の照合キーが重複しています",
        "excluded" => "検査対象から除外されました",
        "missingResource" => "保存 JSON に対象がありません",
        "invalidResource" or "invalidResponse" => "取得データの形式または対象が不正です",
        "invalidOrUnsupportedPath" or "evaluationFailed" => "追加確認の式を評価できません",
        "invalidBindings" => "Azure の対応ファイルを確認してください",
        "authenticationFailed" => "Azure CLI の認証に失敗しました",
        "accessDenied" => "読み取りが拒否されました",
        "resourceNotFound" => "Azure に対象が見つかりません",
        "throttled" => "要求が制限されました",
        "collectionTimeout" => "取得がタイムアウトしました",
        "collectionFailed" => "構成の取得に失敗しました",
        "invalidSnapshot" => "保存 JSON の形式を確認してください",
        "inputReadFailed" => "入力を読み込めません",
        _ => $"検査エラー ({H(check.Reason)})"
    };
}
