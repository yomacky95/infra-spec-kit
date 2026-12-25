namespace InfraSpecKit.Core;

// Positions refer to the already protected and sorted report model, never to the input YAML.
public sealed record ChangeLine(int Number, string ResourceId, string Target, string Requirements,
    string Kind, string Area, string Location, int? ResourceIndex, int? ParameterIndex, string Destination);

public sealed record ReviewCatalog(string Identity, string Status, IReadOnlyList<ReviewEdit> Edits)
{
    public bool Matched => Status == "matched";
    public string Heading => Status switch
    {
        "matched" => "表示名の編集候補",
        "notFound" => "型未登録",
        "apiVersionMismatch" => "API 版不一致",
        _ => throw new InvalidDataException()
    };
}
public sealed record ReviewEdit(string Path, string Action, IReadOnlyList<int> Changes);

public sealed record DesignReview(IReadOnlyList<ChangeLine> Lines, IReadOnlyList<ReviewCatalog> Catalogs)
{
    public string Summary => Lines.Count == 0 ? "変更なし" : $"設計差分 {Lines.Count}件";

    public string CatalogSummary => Catalogs.Count == 0 ? "表示カタログ未指定" :
        $"表示名の編集候補　変更分 {Catalogs.Sum(g => g.Edits.Count(e => e.Changes.Count > 0))}件" +
        $" ／ 新版全体 {Catalogs.Sum(g => g.Edits.Count)}件" +
        (Catalogs.Any(g => !g.Matched) ? "（一致したカタログのみ）" : "");

    internal static DesignReview Create(Design design, ReviewPlan plan,
        Dictionary<DesignDifference, ChangeOrigin> origins, IReadOnlyList<Catalog?> catalogs,
        IReadOnlyList<CatalogMatch>? matches)
    {
        var indexes = design.Resources.Index().ToDictionary(pair => pair.Item.Id, pair => pair.Index);
        var resources = plan.Resources.ToDictionary(r => r.ResourceId);
        var lines = new List<ChangeLine>();
        var affected = new Dictionary<(int Resource, string Path), List<int>>();
        var fields = IndexFields(design, plan.Changes!, indexes, catalogs);
        foreach (var change in plan.Changes!)
        {
            int number = lines.Count + 1;
            var info = resources[change.ResourceId];
            bool removed = change.Kind == "removed";
            bool exists = indexes.TryGetValue(change.ResourceId, out int index);
            var resource = exists ? design.Resources[index] : null;
            var catalog = exists ? catalogs[index] : null;
            string path = change.Path;
            var origin = origins.GetValueOrDefault(change);
            string? old = origin?.PreviousPath;
            bool Protected(string p) => Redaction.IsProtectedIdentifier(p) ||
                Redaction.Pointer(p, key => catalog?.IsSensitive(key) == true) != p;
            bool hidden = origin?.Protected == true || Protected(path) || (old is not null && Protected(old));
            bool settings = change.Area == "expected";
            int? parameter = null;
            string label = "";
            if (!removed && resource is not null && fields.TryGetValue((change.ResourceId, path), out var parameters) &&
                IncludesSettings(change))
            {
                // An added subtree counts once, even when several leaves need display names.
                foreach (var i in parameters)
                {
                    var field = resource.Parameters[i];
                    var key = (index, field.Path);
                    if (!affected.TryGetValue(key, out var numbers))
                        affected[key] = numbers = [];
                    if (numbers.Count == 0 || numbers[^1] != number)
                        numbers.Add(number);
                    if (!settings || hidden || field.IsMasked || Protected(field.Path) || parameter.HasValue)
                        continue;
                    parameter = i;
                    if (path == field.Path && field.Name != path && field.Name != Redaction.Mask)
                        label = field.Name + "\n";
                }
            }

            bool canLink = !removed && exists && !hidden && (!settings || parameter.HasValue);
            string destination = removed ? "旧版のみ" : !canLink ? "保護対象・リンクなし" :
                parameter.HasValue ? "設定へ" : "リソースへ";
            string location = hidden ? "保護対象" : path.Length == 0 ? "全体" :
                removed ? $"旧 {path}" : old is not null && old != path ? $"旧 {old}\n新 {path}" : path;
            string target = resource?.Target is { } t ? $"{t.Name}（{t.Id}）" :
                resource is null ? "旧版のみ" : design.ResourceGroup;
            var requirements = removed ? info.PreviousRequirements : info.Requirements;
            lines.Add(new(number, change.ResourceId, target, string.Join(", ", requirements ?? []),
                KindLabel(change.Kind), AreaLabel(change.Area, path), label + location,
                canLink ? index : null, parameter, destination));
        }

        if (matches is null)
            return new(lines, []);
        return new(lines, CatalogGroups(design, matches, affected));
    }

    private static bool IncludesSettings(DesignDifference change) =>
        change.Area is "expected" or "arrayMatching" || (change.Area == "resource" && change.Path == "");

    // Match complete pointer segments only. Index once, including changed ancestors,
    // so a large review does not scan all parameters again for every difference.
    private static Dictionary<(string Id, string Path), List<int>> IndexFields(Design design,
        IReadOnlyList<DesignDifference> changes, Dictionary<string, int> indexes, IReadOnlyList<Catalog?> catalogs)
    {
        var fields = new Dictionary<(string, string), List<int>>();
        foreach (var c in changes)
        {
            if (c.Kind == "removed" || !IncludesSettings(c))
                continue;
            // A catalog can collapse an entire branch into one masked parameter. Associate
            // the review action with that parent only. Never link to a hidden descendant.
            var catalog = catalogs[indexes[c.ResourceId]];
            string visible = Redaction.Pointer(c.Path, key => catalog?.IsSensitive(key) == true);
            if (!fields.TryGetValue((c.ResourceId, visible), out var indices))
                fields[(c.ResourceId, visible)] = indices = [];
            fields[(c.ResourceId, c.Path)] = indices;
        }
        foreach (var resource in design.Resources)
        {
            foreach (var (index, field) in resource.Parameters.Index())
            {
                string path = field.Path;
                while (true)
                {
                    if (fields.TryGetValue((resource.Id, path), out var positions))
                        positions.Add(index);
                    int slash = path.LastIndexOf('/');
                    if (slash < 0)
                        break;
                    path = path[..slash];
                }
            }
        }
        return fields;
    }

    private static List<ReviewCatalog> CatalogGroups(Design design, IReadOnlyList<CatalogMatch> matches,
        Dictionary<(int Resource, string Path), List<int>> affected)
    {
        var edits = CatalogEditPlan.FromDesign(design, matches);
        if (edits.Status == "error")
            throw new InvalidDataException("Cannot identify protected catalog paths.");
        var groups = new List<ReviewCatalog>();
        foreach (var (group, editGroup) in CatalogKey.Groups(design).Zip(edits.Groups))
        {
            var c = editGroup.Coverage;
            string identity = $"{c.Provider} / {c.ResourceType} / API {c.ApiVersion}";
            if (c.CatalogVersion is not null)
                identity += $" / カタログ {c.CatalogVersion}";
            groups.Add(new(identity, c.Status, editGroup.Edits.Select(edit =>
                new ReviewEdit(edit.Path, edit.Kind.ToString().ToUpperInvariant(),
                    group.SelectMany(r => affected.GetValueOrDefault((r.Index, edit.Path)) ?? [])
                        .Distinct().Order().ToArray())).OrderByDescending(edit => edit.Changes.Count > 0).ToArray()));
        }
        return groups;
    }

    public static string KindLabel(string kind) => kind switch
    {
        "added" => "追加",
        "removed" => "削除",
        "typeChanged" => "型変更",
        "changed" => "変更",
        _ => throw new InvalidDataException()
    };

    public static string AreaLabel(string area, string path = "") => area switch
    {
        "expected" => "設定",
        "arrayMatching" => "配列の照合規則",
        "target" => "管理対象",
        "resource" when path.StartsWith("/assertions", StringComparison.Ordinal) => "追加確認",
        "resource" when path.StartsWith("/design/requirements", StringComparison.Ordinal) => "要件",
        "resource" => "リソース",
        _ => throw new InvalidDataException()
    };
}
