namespace InfraSpecKit.Core;

// A presentation-only lookup for the current design. Never attach it to recorded outcomes.
public sealed class ComparisonLabels
{
    private readonly Dictionary<string, ReviewFields?> resources;

    private ComparisonLabels(ReviewPlan plan) =>
        resources = plan.Resources.ToDictionary(r => r.ResourceId, r => r.Fields, StringComparer.Ordinal);

    public static ComparisonLabels Prepare(string yaml, IEnumerable<CatalogSource> catalogs, string? version) =>
        new(ReviewPlan.Prepare(yaml, null, catalogs, version) ?? throw new InvalidDataException());

    public (string Path, string? Name) Resolve(CheckChange change)
    {
        if (change.AssertionId is not null || change.ResourceId is not { } id ||
            resources.GetValueOrDefault(id) is not { } fields)
            return (change.Path, null);

        // A catalog can mark a parent even when neither run needed a catalog.
        var path = Redaction.Pointer(change.Path, fields.Sensitive.Contains);
        if (change.Kind == "incomparable" || Redaction.IsProtectedIdentifier(id) ||
            path != change.Path || fields.Sensitive.Contains(path))
            return (path, null);
        return (path, fields.Names.GetValueOrDefault(path));
    }
}
