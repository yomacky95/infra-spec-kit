using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record ReviewResource(string ResourceId, IReadOnlyList<string>? PreviousRequirements,
    IReadOnlyList<string>? Requirements);

public sealed record DesignDifference(string ResourceId, string Area, string Path, string Kind);

// Only logical identifiers, paths and classifications cross the reporting boundary.
public sealed record ReviewPlan(IReadOnlyList<ReviewResource> Resources, IReadOnlyList<DesignDifference>? Changes)
{
    public static ReviewPlan? Prepare(string yaml, string? baseline)
    {
        if (!SpecificationValidator.ReadForComparison(yaml, out var current).Valid)
            return null;
        JsonElement previous = default;
        if (baseline is not null && !SpecificationValidator.ReadForComparison(baseline, out previous).Valid)
            return null;

        var resources = new List<ReviewResource>();
        List<DesignDifference>? changes = baseline is null ? null : [];
        var before = Index(previous, "resources");
        var after = Index(current, "resources");
        var oldTargets = Index(previous, "targets");
        var newTargets = Index(current, "targets");
        var labels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in after.Keys.Union(before.Keys, StringComparer.Ordinal))
        {
            var label = Redaction.Text(id);
            // Two redacted identifiers must never associate checks with the wrong requirements.
            if (!labels.Add(label))
                return null;
            before.TryGetValue(id, out var old);
            after.TryGetValue(id, out var next);
            resources.Add(new(label, Requirements(old), Requirements(next)));
            if (changes is null)
                continue;

            if (old.ValueKind == JsonValueKind.Undefined || next.ValueKind == JsonValueKind.Undefined)
            {
                changes.Add(new(label, "resource", "", old.ValueKind == JsonValueKind.Undefined ? "added" : "removed"));
                continue;
            }

            foreach (string key in Keys(old, next))
            {
                old.TryGetProperty(key, out var left);
                next.TryGetProperty(key, out var right);
                bool expected = key == "expected";
                Compare(left, right, expected ? "" : "/" + key, label, expected ? "expected" : "resource", changes);
            }
            Compare(Target(previous, old, oldTargets), Target(current, next, newTargets), "", label, "target", changes);
        }
        return new(resources, changes);
    }

    private static Dictionary<string, JsonElement> Index(JsonElement root, string key) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(key, out var items)
            ? items.EnumerateArray().ToDictionary(x => x.GetProperty("id").GetString()!, StringComparer.Ordinal)
            : new(StringComparer.Ordinal);

    private static JsonElement Target(JsonElement root, JsonElement item, Dictionary<string, JsonElement> targets) =>
        item.TryGetProperty("target", out var reference) ? targets[reference.GetString()!] : root.GetProperty("target");

    private static string[]? Requirements(JsonElement resource)
    {
        if (resource.ValueKind == JsonValueKind.Undefined)
            return null;
        return resource.TryGetProperty("design", out var design) && design.TryGetProperty("requirements", out var ids)
            ? ids.EnumerateArray().Select(id => Redaction.Text(id.GetString()!)).ToArray() : [];
    }

    private static IEnumerable<string> Keys(JsonElement before, JsonElement after) =>
        before.EnumerateObject().Select(p => p.Name).Union(after.EnumerateObject().Select(p => p.Name),
            StringComparer.Ordinal).Order(StringComparer.Ordinal);

    private static void Compare(JsonElement before, JsonElement after, string path, string id, string area,
        List<DesignDifference> changes, bool sensitive = false)
    {
        string kind;
        if (before.ValueKind == JsonValueKind.Undefined)
            kind = "added";
        else if (after.ValueKind == JsonValueKind.Undefined)
            kind = "removed";
        else if (JsonElement.DeepEquals(before, after))
            return;
        else if (sensitive)
            kind = "changed";
        else if (StrictJson.TypeName(before) != StrictJson.TypeName(after))
            kind = "typeChanged";
        else if (before.ValueKind == JsonValueKind.Object)
        {
            foreach (var key in Keys(before, after))
            {
                before.TryGetProperty(key, out var left);
                after.TryGetProperty(key, out var right);
                Compare(left, right, YamlReader.Child(path, key), id, area, changes,
                    Redaction.HideChildren(before, key) || Redaction.HideChildren(after, key));
            }
            return;
        }
        else if (before.ValueKind == JsonValueKind.Array)
        {
            int n = before.GetArrayLength(), m = after.GetArrayLength();
            for (int i = 0; i < Math.Max(n, m); i++)
                Compare(i < n ? before[i] : default, i < m ? after[i] : default, $"{path}/{i}", id, area, changes);
            return;
        }
        else
            kind = "changed";
        changes.Add(new(id, area, Redaction.Text(path), kind));
    }
}
