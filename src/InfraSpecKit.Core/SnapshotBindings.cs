using System.Text.Json;

namespace InfraSpecKit.Core;

// Responses borrow the strict document and are indexed in design order.
internal sealed class SnapshotBindings
{
    // Envelope errors invalidate the entire test; missing, excluded and non-object
    // responses have always been reported individually by test --snapshot.
    public List<(string Code, int? Index)> Errors { get; } = [];
    public List<(JsonElement Value, string? Reason)> Entries { get; } = [];

    public static SnapshotBindings Bind(IReadOnlyList<ResourceTest> resources, JsonElement root)
    {
        var result = new SnapshotBindings();
        if (root.ValueKind != JsonValueKind.Object ||
            root.EnumerateObject().Any(p => p.Name is not ("resources" or "skipped")) ||
            !root.TryGetProperty("resources", out var data) || data.ValueKind != JsonValueKind.Object)
        {
            result.Errors.Add(("invalidSnapshot", null));
            return result;
        }

        var ids = resources.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        var responses = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        bool extra = false;
        foreach (var field in data.EnumerateObject())
        {
            if (ids.Contains(field.Name))
                responses.Add(field.Name, field.Value);
            else
                extra = true;
        }
        if (extra)
            result.Errors.Add(("unexpectedResource", null));

        var skipped = new HashSet<string>(StringComparer.Ordinal);
        var repeated = new HashSet<string>(StringComparer.Ordinal);
        if (root.TryGetProperty("skipped", out var exclusions))
        {
            if (exclusions.ValueKind != JsonValueKind.Array ||
                exclusions.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
            {
                result.Errors.Add(("invalidSkipped", null));
                return result;
            }
            foreach (var item in exclusions.EnumerateArray())
            {
                string key = item.GetString()!;
                if (!skipped.Add(key))
                    repeated.Add(key);
            }
            if (!skipped.IsSubsetOf(ids))
                result.Errors.Add(("unknownSkipped", null));
            if (!repeated.IsSubsetOf(ids))
                result.Errors.Add(("duplicateSkipped", null));
        }

        for (int i = 0; i < resources.Count; i++)
        {
            string id = resources[i].Id;
            bool found = responses.TryGetValue(id, out var actual);
            bool skip = skipped.Contains(id);
            if (repeated.Contains(id))
                result.Errors.Add(("duplicateSkipped", i));
            if (skip && found)
                result.Errors.Add(("conflictingSkipped", i));

            string? reason = null;
            if (found && actual.ValueKind != JsonValueKind.Object)
                reason = "invalidResource";
            else if (!found && !skip)
                reason = "missingResource";
            else if (!found && !repeated.Contains(id))
                reason = "excluded";
            result.Entries.Add((actual, reason));
        }
        return result;
    }
}
