using InfraSpecKit.Core;

namespace InfraSpecKit.Cli.Html;

internal sealed partial class HtmlRenderer
{
    private readonly Dictionary<string, List<int>> returnLinks = [];

    private void Changes(DesignReview review)
    {
        output.WriteLine("<section id=\"changes\" tabindex=\"-1\"><h2>設計差分</h2>");
        output.WriteLine($"<p class=\"notice\"><b>{review.Summary}</b>{review.CatalogSummary}</p>");
        output.WriteLine("<p>旧版 → 新版　削除は設計から外れた項目です。構成テストは未実行です。</p>");
        foreach (var line in review.Lines)
        {
            output.WriteLine($"<article id=\"change{line.Number}\" tabindex=\"-1\"><h3>{line.Number}　{line.Kind} ／ {line.Area}</h3>");
            output.WriteLine($"<p>{H(line.Target)}　<strong>{H(line.ResourceId)}</strong></p>");
            output.WriteLine($"<code>{H(line.Location)}</code>");
            if (line.Requirements.Length > 0)
                output.WriteLine($"<p>関連要件 ID　{H(line.Requirements)}</p>");
            if (line.ResourceIndex is int index)
            {
                string id = line.ParameterIndex is int p ? $"p{Number(index)}.{Number(p)}" : $"r{Number(index)}";
                if (!returnLinks.TryGetValue(id, out var numbers))
                    returnLinks[id] = numbers = [];
                numbers.Add(line.Number);
                output.WriteLine($"<a href=\"#{id}\">差分 {line.Number}　{line.Destination} ↓</a>");
            }
            else
                output.WriteLine($"<small>{line.Destination}</small>");
            output.WriteLine("</article>");
        }

        foreach (var catalog in review.Catalogs)
        {
            output.WriteLine($"<h3>{catalog.Heading}</h3><code>{H(catalog.Identity)}</code>");
            if (catalog.Edits.Count == 0)
            {
                Paragraph(catalog.Matched ? "編集候補なし" : "対象のカタログを確認してください");
                continue;
            }
            output.WriteLine("<dl class=\"edit-list\">");
            foreach (var edit in catalog.Edits)
            {
                output.WriteLine($"<dt>{edit.Action}</dt><dd><code>{H(edit.Path)}</code>");
                if (edit.Changes.Count == 0)
                    output.WriteLine("変更分以外");
                foreach (int n in edit.Changes)
                    output.WriteLine($"<a href=\"#change{n}\">差分 {n} ↑</a> ");
                output.WriteLine("</dd>");
            }
            output.WriteLine("</dl>");
        }
        output.WriteLine("</section>");
    }

    private void ReturnLinks(string id)
    {
        if (!returnLinks.TryGetValue(id, out var numbers))
            return;
        foreach (int n in numbers)
            output.WriteLine($"<a href=\"#change{n}\">差分 {n} へ戻る ↑</a> ");
    }
}
