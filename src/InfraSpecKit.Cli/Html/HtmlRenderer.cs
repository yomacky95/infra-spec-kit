using System.Globalization;
using System.Net;
using System.Text;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli.Html;

internal sealed partial class HtmlRenderer(TextWriter output, bool testSpec)
{
    private readonly string title = testSpec ? "テスト仕様書" : "インフラ設計書";

    public static void Write(Design design, Stream stream, bool testSpec)
    {
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\n" };
        new HtmlRenderer(writer, testSpec).Document(design);
    }

    // User input is only inserted in text nodes. Fragment identifiers use document positions.
    internal static string H(string text) => WebUtility.HtmlEncode(text.ReplaceLineEndings("\n"));
    private static string Number(int index) => (index + 1).ToString("D2", CultureInfo.InvariantCulture);

    private static string ReadCss(string resource)
    {
        using var css = new StreamReader(typeof(HtmlRenderer).Assembly.GetManifestResourceStream(resource)!);
        return css.ReadToEnd().ReplaceLineEndings("\n");
    }

    internal static void Head(TextWriter output, string title, bool comparison = false, bool changes = false)
    {
        var styles = ReadCss("Report.css");
        if (comparison)
            styles += ReadCss("Comparison.css");
        if (changes)
            styles += """
                #changes article { scroll-margin-top: 1em; padding-inline: 12px }
                #changes .edit-list dd { white-space: normal }
                #changes .edit-list dt { color: var(--accent); font-weight: bold }
                #changes .edit-list dd, #changes .edit-list dt { padding-block: 6px; border-bottom: 1px solid var(--line) }
                #changes article:target { background: var(--tint); outline: 2px solid var(--accent) }
                #changes a, a[href^="#change"] { text-decoration: underline; text-underline-offset: 3px }
                @media print { #changes article { break-inside: avoid } }
                """;
        output.WriteLine($"""
            <!DOCTYPE html>
            <html lang="ja">
            <head>
            <meta charset="utf-8" />
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'" />
            <meta name="viewport" content="width=device-width, initial-scale=1" />
            <title>{H(title)}</title>
            <style>{styles}</style>
            </head>
            """);
    }

    private void Document(Design design)
    {
        int settings = design.Resources.Sum(r => r.Parameters.Count);
        int checks = design.Resources.Sum(r => r.Assertions.Count);
        var requirements = design.Resources.Index()
            .SelectMany(item => item.Item.RequirementIds.Distinct(StringComparer.Ordinal)
                .Select(id => (Id: id, Resource: item)))
            .ToLookup(x => x.Id, x => x.Resource, StringComparer.Ordinal);
        Head(output, $"{design.Project} | {title}", changes: design.Review is not null);
        output.WriteLine($"""
            <body id="top" class="{(testSpec ? "tests" : "design")}">
            <header><div class="wrap bar"><b class="brand"><i aria-hidden="true"></i>InfraSpecKit</b>
            <span>{title}</span><strong>{H(design.Environment)}</strong></div></header>
            <div class="wrap layout">
            <nav aria-label="目次"><a href="#top">概要</a>{(design.Review is null ? "" : "<a href=\"#changes\">設計差分</a>")}<h2>リソース</h2>
            """);
        foreach (var (i, resource) in design.Resources.Index())
            output.WriteLine($"<a href=\"#r{Number(i)}\"><small>{Number(i)}</small>{H(resource.Name)}</a>");
        if (requirements.Count > 0)
            output.WriteLine("<a href=\"#requirements\">要件対応表</a>");
        if (design.Targets.Count > 0)
            output.WriteLine("<a href=\"#targets\">管理対象一覧</a>");
        if (design.ChangeHistory.Count > 0)
            output.WriteLine("<a href=\"#history\">変更履歴</a>");
        output.WriteLine($"""
            </nav>
            <main>
            <section class="intro">
            <h1>{H(design.Project)}</h1>
            """);
        Paragraph(design.Description);
        output.WriteLine($"<div class=\"stats\"><span>リソース <b>{design.Resources.Count}</b></span><span>設定項目 <b>{settings}</b></span>");
        if (checks > 0)
            output.WriteLine($"<span>追加確認 <b>{checks}</b></span>");
        if (design.Targets.Count > 0)
            output.WriteLine($"<span>管理対象 <b>{design.Targets.Count}</b></span>");
        else
            output.WriteLine($"<span>{H(design.Provider)} / {H(design.ResourceGroup)}</span>");
        output.WriteLine("</div>");
        if (testSpec)
            output.WriteLine("<p class=\"notice\"><b>未実行</b>論理 ID とパスで対象を特定し、実際の値と型を期待値に照らして確認します。</p>");
        output.WriteLine("</section>");

        if (design.Review is { } review)
            Changes(review);
        foreach (var (i, resource) in design.Resources.Index())
            Resource(Number(i), resource);
        if (requirements.Count > 0)
        {
            output.WriteLine("<section id=\"requirements\"><h2>要件対応表</h2><dl>");
            foreach (var group in requirements)
            {
                output.WriteLine($"<dt>{H(group.Key)}</dt><dd>");
                foreach (var (i, resource) in group)
                    output.WriteLine($"<a href=\"#r{Number(i)}\">{Number(i)}　{H(resource.Id)}</a>");
                output.WriteLine("</dd>");
            }
            output.WriteLine("</dl></section>");
        }
        if (design.Targets.Count > 0)
        {
            output.WriteLine("<section id=\"targets\"><h2>管理対象一覧</h2>");
            foreach (var target in design.Targets)
            {
                output.WriteLine($"<h3>{H(target.Name)} <small>{H(target.Id)} / {H(target.ProviderName)}</small></h3><dl>");
                foreach (var field in target.Fields)
                    Field(field.Label, field.Value);
                output.WriteLine("</dl>");
            }
            output.WriteLine("</section>");
        }
        if (design.ChangeHistory.Count > 0)
        {
            output.WriteLine("<section id=\"history\"><h2>変更履歴</h2>");
            foreach (var change in design.ChangeHistory)
            {
                string revision = change.Revision.Length == 0 ? "" : $"　版 {H(change.Revision)}";
                output.WriteLine($"<article><small>{H(change.Date)}{revision}　{H(change.Author)}</small><h3>{H(change.Summary)}</h3>");
                Paragraph(change.Details);
                output.WriteLine("</article>");
            }
            output.WriteLine("</section>");
        }
        output.WriteLine("<footer><a href=\"#top\">概要へ戻る ↑</a></footer></main></div></body></html>");
    }

    private void Resource(string number, DesignResource resource)
    {
        output.WriteLine($"""
            <section class="resource" id="r{number}">
            <div class="heading"><span>{number}</span><div>
            <h2>{H(resource.Name)}</h2><small>{H(resource.TypeLabel)}</small>
            </div></div>
            """);
        ReturnLinks("r" + number);
        output.WriteLine("<dl>");
        Field("論理 ID", resource.Id);
        if (resource.Target is { } target)
            Field("管理対象", $"{target.Name}（{target.Id} / {target.ProviderName}）");
        Field("用途", resource.Purpose);
        Field("設計理由", resource.Rationale);
        Field("関連要件 ID", resource.Requirements);
        Field("備考", resource.Notes);
        output.WriteLine("</dl>");
        output.WriteLine($"<p class=\"api\">{H(resource.Type)}　/　API {H(resource.ApiVersion)}");
        if (resource.CatalogVersion.Length > 0)
            output.WriteLine($"　/　カタログ {H(resource.CatalogVersion)}");
        output.WriteLine("</p>");
        if (resource.ArrayRules.Count > 0)
        {
            output.WriteLine("<h3>配列の照合規則</h3><dl class=\"array-rules\">");
            foreach (var rule in resource.ArrayRules)
                output.WriteLine($"<dt><code>{H(rule.Path)}</code></dt><dd>照合キー <strong>{H(rule.Key)}</strong>　順序不問</dd>");
            output.WriteLine("</dl><p class=\"notice\">同じキーの要素を照合します。キーは重複しない文字列です。指定のない配列は順序も検査します。</p>");
        }
        output.WriteLine(testSpec
            ? "<table><caption>設計値の照合</caption><thead><tr><th>No.</th><th>確認項目・パス</th><th>期待値・型</th><th>確認条件</th></tr></thead><tbody>"
            : "<table><caption>パラメーター設定</caption><thead><tr><th>分類</th><th>設定項目・パス</th><th>設計値・型</th><th>設定の意味</th></tr></thead><tbody>");
        foreach (var (i, p) in resource.Parameters.Index())
        {
            string reference = $"{number}.{Number(i)}";
            output.WriteLine($"<tr id=\"p{reference}\"><td>{(testSpec ? reference : H(p.Category))}</td><th scope=\"row\">");
            ReturnLinks("p" + reference);
            if (p.Name != p.Path)
                output.WriteLine(H(p.Name));
            output.WriteLine($"<code>{H(p.Path)}</code></th><td>");
            string primary = testSpec ? p.Value : p.DisplayValue;
            string secondary = testSpec ? p.DisplayValue : p.Value;
            output.WriteLine($"<strong>{H(primary)}</strong>");
            if (primary != secondary)
                output.WriteLine($"<code>{H(secondary)}</code>");
            output.WriteLine($"<small>{H(p.Type)}</small></td><td>");
            if (p.IsMatchingKey)
                output.WriteLine("照合キー（値は非表示）");
            else if (testSpec)
                output.WriteLine(p.IsMasked ? "機密値のため別途確認" : p.Type switch
                {
                    "null" => "項目が存在し、値が null であること",
                    "object" => "オブジェクトが存在すること",
                    "array" => "空の配列であること",
                    "boolean" => "真偽値が一致すること",
                    "number" => "数値が一致すること",
                    _ => "文字列が一致すること"
                });
            else
                output.WriteLine(p.Description.Length == 0 ? "—" : H(p.Description));
            output.WriteLine("</td></tr>");
        }
        output.WriteLine("</tbody></table>");
        if (resource.Assertions.Count > 0)
        {
            output.WriteLine("<table><caption>追加確認</caption><thead><tr><th>確認 ID</th><th>JSONPath</th><th>条件</th><th>確認内容</th></tr></thead><tbody>");
            foreach (var a in resource.Assertions)
                output.WriteLine($"<tr><th scope=\"row\">{H(a.Id)}</th><td><code>{H(a.Path)}</code></td><td>存在すること<code>{H(a.Operator)}</code></td><td>{H(a.Description)}</td></tr>");
            output.WriteLine("</tbody></table>");
        }
        output.WriteLine("</section>");
    }

    private void Field(string label, string value)
    {
        if (value.Length > 0)
            output.WriteLine($"<dt>{H(label)}</dt><dd>{H(value)}</dd>");
    }

    private void Paragraph(string text)
    {
        if (text.Length > 0)
            output.WriteLine($"<p>{H(text)}</p>");
    }
}
