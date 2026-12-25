using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record ReviewResource(string ResourceId, IReadOnlyList<string>? PreviousRequirements,
    IReadOnlyList<string>? Requirements)
{
    // Presentation metadata stays out of the evidence JSON.
    internal ReviewFields? Fields { get; init; }

    public string? DisplayName(string path) => Fields?.Names.GetValueOrDefault(path);
}

internal sealed record ReviewFields(IReadOnlyDictionary<string, string> Names, IReadOnlySet<string> Sensitive);

public sealed record DesignDifference(string ResourceId, string Area, string Path, string Kind);

// Only render needs the origin. Keep it out of both the evidence JSON and record equality.
internal sealed record ChangeOrigin(string? PreviousPath, bool Protected);

// Only logical identifiers, paths, classifications and protected display names cross the reporting boundary.
public sealed record ReviewPlan(IReadOnlyList<ReviewResource> Resources, IReadOnlyList<DesignDifference>? Changes)
{
    public static ReviewPlan? Prepare(string yaml, string? baseline) => Prepare(yaml, baseline, null, null);

    public static ReviewPlan? Prepare(string yaml, string? baseline, IEnumerable<CatalogSource>? catalogs, string? version)
    {
        var resolved = new Dictionary<string, Catalog>(StringComparer.Ordinal);
        if (!SpecificationValidator.ReadForReview(yaml, catalogs, version, out var current, resolved).Valid)
            return null;
        JsonElement previous = default;
        if (baseline is not null && !SpecificationValidator.ReadForComparison(baseline, out previous).Valid)
            return null;

        return Build(current, previous, resolved);
    }

    internal static ReviewPlan? Build(JsonElement current, JsonElement previous,
        Dictionary<string, Catalog>? resolved = null, Dictionary<DesignDifference, ChangeOrigin>? origins = null)
    {
        var resources = new List<ReviewResource>();
        List<DesignDifference>? changes = previous.ValueKind == JsonValueKind.Undefined ? null : [];
        var before = Index(previous, "resources");
        var after = Index(current, "resources");
        var oldTargets = Index(previous, "targets");
        var newTargets = Index(current, "targets");
        var labels = new HashSet<string>(StringComparer.Ordinal);
        var fields = new Dictionary<Catalog, ReviewFields>(ReferenceEqualityComparer.Instance);
        foreach (var id in after.Keys.Union(before.Keys, StringComparer.Ordinal))
        {
            var label = Redaction.Text(id);
            // Two redacted identifiers must never associate checks with the wrong requirements.
            if (!labels.Add(label))
                return null;
            before.TryGetValue(id, out var old);
            after.TryGetValue(id, out var next);
            var catalog = resolved?.GetValueOrDefault(id);
            if (catalog is not null && !fields.ContainsKey(catalog))
                fields.Add(catalog, DisplayFields(catalog));
            resources.Add(new(label, Requirements(old), Requirements(next))
            {
                Fields = catalog is null ? null : fields[catalog]
            });
            if (changes is null)
                continue;

            if (old.ValueKind == JsonValueKind.Undefined || next.ValueKind == JsonValueKind.Undefined)
            {
                changes.Add(new(label, "resource", "", old.ValueKind == JsonValueKind.Undefined ? "added" : "removed"));
                continue;
            }

            var comparison = new DesignComparison(label, changes, old, next, origins);
            comparison.CompareResource(Target(previous, old, oldTargets), Target(current, next, newTargets));
        }
        return new(resources, changes);
    }

    private static ReviewFields DisplayFields(Catalog catalog)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, display) in catalog.Display)
        {
            var name = Catalog.DisplayName(display);
            if (name is null or Redaction.Mask || name == path || Redaction.IsProtectedIdentifier(path) ||
                Redaction.Pointer(path, catalog.IsSensitive) != path)
                continue;
            names.Add(path, name);
        }
        var sensitive = catalog.Properties.Keys.Concat(catalog.Policy.Keys)
            .Where(catalog.IsSensitive)
            .Where(path => !Redaction.IsProtectedIdentifier(path) && Redaction.Pointer(path, catalog.IsSensitive) == path)
            .ToHashSet(StringComparer.Ordinal);
        return new(names, sensitive);
    }

    private static Dictionary<string, JsonElement> Index(JsonElement root, string key) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(key, out var items)
            ? items.EnumerateArray().ToDictionary(x => x.GetProperty("id").GetString()!, StringComparer.Ordinal)
            : new(StringComparer.Ordinal);

    private static JsonElement Target(JsonElement root, JsonElement item, Dictionary<string, JsonElement> targets) =>
        item.TryGetProperty("target", out var reference) ? targets[reference.GetString()!] : root.GetProperty("target");

    internal static string[]? Requirements(JsonElement resource)
    {
        if (resource.ValueKind == JsonValueKind.Undefined)
            return null;
        return resource.TryGetProperty("design", out var design) && design.TryGetProperty("requirements", out var ids)
            ? ids.EnumerateArray().Select(id => Redaction.Text(id.GetString()!)).ToArray() : [];
    }
}
