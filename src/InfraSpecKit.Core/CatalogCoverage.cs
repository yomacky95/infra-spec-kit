namespace InfraSpecKit.Core;

public sealed record DisplayCoverageGroup(string Provider, string ResourceType, string ApiVersion,
    string Status, string? CatalogVersion, int TotalPaths, IReadOnlyList<string> MissingPaths);

public sealed record CatalogCoverage(string Status, IReadOnlyList<DisplayCoverageGroup> Groups,
    IReadOnlyList<string> ErrorCodes)
{
    public static CatalogCoverage Check(string yaml, IEnumerable<CatalogSource> catalogs, string? version = null)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        var validation = SpecificationValidator.ReadDesign(yaml, "design.yaml", out var design, catalogs, version);
        if (!validation.Valid)
        {
            // Validation diagnostics may include design-specific identifiers and paths.
            return new("error", [], validation.Diagnostics.Select(d => d.Code).Distinct().Order(StringComparer.Ordinal).ToArray());
        }

        var groups = new List<DisplayCoverageGroup>();
        foreach (var group in CatalogKey.Groups(design!))
        {
            var key = group.Key;
            var match = validation.Catalogs![group.First().Index];
            if (Redaction.IsProtectedIdentifier(key.ResourceType) || Redaction.IsProtectedIdentifier(key.ApiVersion) ||
                (match.CatalogVersion is not null && Redaction.IsProtectedIdentifier(match.CatalogVersion)))
                return new("error", [], ["protectedIdentifier"]);

            var paths = new HashSet<string>(StringComparer.Ordinal);
            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var parameter in group.SelectMany(item => item.Resource.Parameters))
            {
                if (Redaction.IsProtectedIdentifier(parameter.Path))
                    return new("error", [], ["protectedIdentifier"]);
                paths.Add(parameter.Path);
                // The report uses the pointer for absent Japanese labels and unedited scaffolds.
                if (parameter.Name == parameter.Path || parameter.Name == Redaction.Mask)
                    missing.Add(parameter.Path);
            }

            groups.Add(new(key.Provider, key.ResourceType, key.ApiVersion, match.Status, match.CatalogVersion,
                paths.Count, missing.ToArray()));
        }

        bool complete = groups.All(g => g.Status == "matched" && g.MissingPaths.Count == 0);
        return new(complete ? "complete" : "incomplete", groups, []);
    }
}
