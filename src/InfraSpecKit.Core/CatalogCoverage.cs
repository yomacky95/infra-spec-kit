namespace InfraSpecKit.Core;

public sealed record DisplayCoverageGroup(string Provider, string ResourceType, string ApiVersion,
    string Status, string? CatalogVersion, int TotalPaths, IReadOnlyList<string> MissingPaths);

public sealed record CatalogCoverage(string Status, IReadOnlyList<DisplayCoverageGroup> Groups,
    IReadOnlyList<string> ErrorCodes)
{
    public static CatalogCoverage Check(string yaml, IEnumerable<CatalogSource> catalogs, string? version = null) =>
        CatalogEditPlan.Create(yaml, catalogs, version).ToCoverage();
}

public enum DisplayEditKind { Add, Update, Review }

public sealed record DisplayEdit(string Path, DisplayEditKind Kind);

public sealed record CatalogEditGroup(DisplayCoverageGroup Coverage, IReadOnlyList<DisplayEdit> Edits);

public sealed record CatalogEditPlan(string Status, IReadOnlyList<CatalogEditGroup> Groups,
    IReadOnlyList<string> ErrorCodes)
{
    public CatalogCoverage ToCoverage() => new(Status, Groups.Select(g => g.Coverage).ToArray(), ErrorCodes);

    public static CatalogEditPlan Create(string yaml, IEnumerable<CatalogSource> catalogs, string? version = null)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        var validation = SpecificationValidator.ReadDesign(yaml, "design.yaml", out var design, catalogs, version);
        if (!validation.Valid)
        {
            // Validation diagnostics may include design-specific identifiers and paths.
            return new("error", [], validation.Diagnostics.Select(d => d.Code).Distinct().Order(StringComparer.Ordinal).ToArray());
        }

        return FromDesign(design!, validation.Catalogs!);
    }

    internal static CatalogEditPlan FromDesign(Design design, IReadOnlyList<CatalogMatch> matches)
    {
        var groups = new List<CatalogEditGroup>();
        foreach (var group in CatalogKey.Groups(design))
        {
            var key = group.Key;
            var match = matches[group.First().Index];
            if (Redaction.IsProtectedIdentifier(key.ResourceType) || Redaction.IsProtectedIdentifier(key.ApiVersion) ||
                (match.CatalogVersion is not null && Redaction.IsProtectedIdentifier(match.CatalogVersion)))
                return new("error", [], ["protectedIdentifier"]);

            var paths = new HashSet<string>(StringComparer.Ordinal);
            var missing = new SortedDictionary<string, DisplayEditKind>(StringComparer.Ordinal);
            foreach (var parameter in group.SelectMany(item => item.Resource.Parameters))
            {
                if (Redaction.IsProtectedIdentifier(parameter.Path))
                    return new("error", [], ["protectedIdentifier"]);
                paths.Add(parameter.Path);
                // The report uses the pointer for absent Japanese labels and unedited scaffolds.
                if (parameter.Name != parameter.Path && parameter.Name != Redaction.Mask)
                    continue;

                // One protected occurrence takes precedence, independent of resource order.
                if (parameter.IsMasked || parameter.Name == Redaction.Mask)
                    missing[parameter.Path] = DisplayEditKind.Review;
                else
                    missing.TryAdd(parameter.Path, parameter.HasDisplayEntry ? DisplayEditKind.Update : DisplayEditKind.Add);
            }

            var coverage = new DisplayCoverageGroup(key.Provider, key.ResourceType, key.ApiVersion,
                match.Status, match.CatalogVersion, paths.Count, missing.Keys.ToArray());
            // Without an exact match there is no catalog to edit. Keep the group status and coverage.
            groups.Add(new(coverage, match.Status == "matched"
                ? missing.Select(pair => new DisplayEdit(pair.Key, pair.Value)).ToArray() : []));
        }

        bool complete = groups.All(g => g.Coverage.Status == "matched" && g.Coverage.MissingPaths.Count == 0);
        return new(complete ? "complete" : "incomplete", groups, []);
    }
}
