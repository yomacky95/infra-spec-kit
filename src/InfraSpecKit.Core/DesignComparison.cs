using System.Text.Json;

namespace InfraSpecKit.Core;

// The inputs have already been validated, including uniqueness of every declared array key.
internal sealed class DesignComparison(string id, List<DesignDifference> changes, JsonElement previous, JsonElement current,
    Dictionary<DesignDifference, ChangeOrigin>? origins)
{
    private readonly Dictionary<string, string> oldRules = ArrayMatching.Read(previous);
    private readonly Dictionary<string, string> newRules = ArrayMatching.Read(current);
    private readonly HashSet<(string Area, string Path)> protectedChanges = [];

    public void CompareResource(JsonElement oldTarget, JsonElement newTarget)
    {
        foreach (string key in Keys(previous, current))
        {
            // Compare rules at their target arrays, independently of declaration order.
            if (key == "arrayMatching")
                continue;
            previous.TryGetProperty(key, out var left);
            current.TryGetProperty(key, out var right);
            bool expected = key == "expected";
            string path = expected ? "" : "/" + key;
            Compare(left, right, path, path, expected ? "expected" : "resource");
        }
        Compare(oldTarget, newTarget, "", "", "target");
    }

    private static IEnumerable<string> Keys(JsonElement before, JsonElement after) =>
        before.EnumerateObject().Select(p => p.Name).Union(after.EnumerateObject().Select(p => p.Name),
            StringComparer.Ordinal).Order(StringComparer.Ordinal);

    // Keep both pointers through nested moves. Removed paths belong to the old design.
    private void Compare(JsonElement before, JsonElement after, string oldPath, string newPath, string area,
        string? hidden = null)
    {
        void Record(string section, string kind)
        {
            if (hidden is not null && !protectedChanges.Add((section, hidden)))
                return;
            string path = hidden ?? (kind == "removed" ? oldPath : newPath);
            var change = new DesignDifference(id, section, Redaction.Text(path), hidden is null ? kind : "changed");
            changes.Add(change);
            origins?.Add(change, new(hidden is null && kind != "added" ? Redaction.Text(oldPath) : null, hidden is not null));
        }

        // Equal JSON may still have different rules beneath it.
        bool checkRules = area == "expected" && (oldRules.Count > 0 || newRules.Count > 0);
        if (!checkRules && before.ValueKind != JsonValueKind.Undefined && after.ValueKind != JsonValueKind.Undefined &&
            JsonElement.DeepEquals(before, after))
            return;

        string? key = null;
        if (checkRules && (before.ValueKind == JsonValueKind.Array || after.ValueKind == JsonValueKind.Array))
        {
            oldRules.TryGetValue(oldPath, out var oldKey);
            newRules.TryGetValue(newPath, out var newKey);
            if (oldKey == newKey)
                key = newKey;
            else
                Record("arrayMatching", oldKey is null ? "added" : newKey is null ? "removed" : "changed");
        }

        if (before.ValueKind == JsonValueKind.Undefined)
            Record(area, "added");
        else if (after.ValueKind == JsonValueKind.Undefined)
            Record(area, "removed");
        else if (StrictJson.TypeName(before) != StrictJson.TypeName(after))
            Record(area, "typeChanged");
        else if (before.ValueKind == JsonValueKind.Object)
        {
            foreach (var field in Keys(before, after))
            {
                bool hadField = before.TryGetProperty(field, out var left);
                bool hasField = after.TryGetProperty(field, out var right);
                string next = YamlReader.Child(newPath, field);
                bool protect = hadField && hasField &&
                    (Redaction.HideChildren(before, field) || Redaction.HideChildren(after, field));
                Compare(left, right, YamlReader.Child(oldPath, field), next, area,
                    hidden ?? (protect ? next : null));
            }
        }
        else if (before.ValueKind == JsonValueKind.Array)
        {
            if (key is not null)
                CompareByKey(before, after, oldPath, newPath, key, hidden);
            else
            {
                int n = before.GetArrayLength(), m = after.GetArrayLength();
                for (int i = 0; i < Math.Max(n, m); i++)
                    Compare(i < n ? before[i] : default, i < m ? after[i] : default,
                        $"{oldPath}/{i}", $"{newPath}/{i}", area, hidden);
            }
        }
        else if (!checkRules || !JsonElement.DeepEquals(before, after))
            Record(area, "changed");
    }

    private void CompareByKey(JsonElement before, JsonElement after, string oldPath, string newPath,
        string key, string? hidden)
    {
        ArrayMatching.Index(before, key, out var remaining);
        foreach (var (i, item) in after.EnumerateArray().Index())
        {
            string path = $"{newPath}/{i}";
            if (remaining.Remove(item.GetProperty(key).GetString()!, out var match))
                Compare(match.Item, item, $"{oldPath}/{match.Index}", path, "expected", hidden);
            else
                Compare(default, item, "", path, "expected", hidden);
        }
        foreach (var (i, item) in remaining.Values.OrderBy(entry => entry.Index))
            Compare(item, default, $"{oldPath}/{i}", "", "expected", hidden);
    }
}
