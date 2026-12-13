using System.Text.Json;

namespace InfraSpecKit.Core;

internal static class ArrayMatching
{
    private static IEnumerable<(string Path, string Key)> Rules(JsonElement resource)
    {
        if (resource.TryGetProperty("arrayMatching", out var rules))
            foreach (var rule in rules.EnumerateArray())
                yield return (rule.GetProperty("path").GetString()!, rule.GetProperty("key").GetString()!);
    }

    // Only called after validation. Paths always refer to the design, even inside a reordered array.
    public static Dictionary<string, string> Read(JsonElement resource) =>
        Rules(resource).ToDictionary(rule => rule.Path, rule => rule.Key, StringComparer.Ordinal);

    public static void Validate(JsonElement resource, ResourceValidator validator)
    {
        if (!resource.TryGetProperty("arrayMatching", out _))
            return;

        var remaining = new Dictionary<string, (string Key, string Location)>(StringComparer.Ordinal);
        int index = 0;
        foreach (var (path, key) in Rules(resource))
        {
            string location = $"/arrayMatching/{index++}";
            if (!remaining.TryAdd(path, (key, location)))
                validator.Error("ISK409", "Duplicate array matching path.", location + "/path");
        }

        // Match canonical pointers from the same traversal used by comparison (including escaped keys).
        Visit(resource.GetProperty("expected"), "");
        foreach (var rule in remaining.Values)
            validator.Error("ISK409", "Path must select an array in expected.", rule.Location + "/path");

        void Visit(JsonElement value, string path)
        {
            if (remaining.Count == 0)
                return;
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in value.EnumerateObject())
                    Visit(property.Value, YamlReader.Child(path, property.Name));
            }
            else if (value.ValueKind == JsonValueKind.Array)
            {
                if (remaining.Remove(path, out var rule))
                {
                    string? error = Index(value, rule.Key, out _);
                    if (error == "invalidArrayKey")
                        validator.Error("ISK410", "Each item must have a non-blank string key.", rule.Location + "/key");
                    else if (error == "duplicateArrayKey")
                        validator.Error("ISK411", "Duplicate array key in expected.", rule.Location + "/key");
                }
                int i = 0;
                foreach (var item in value.EnumerateArray())
                    Visit(item, $"{path}/{i++}");
            }
        }
    }

    // Validate the whole array before comparing anything. Invalid keys take precedence over duplicates.
    public static string? Index(JsonElement array, string key, out Dictionary<string, (int Index, JsonElement Item)> items)
    {
        items = new(StringComparer.Ordinal);
        bool duplicate = false;
        foreach (var (index, item) in array.EnumerateArray().Index())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(key, out var field) ||
                field.ValueKind != JsonValueKind.String || field.GetString() is not { } value || string.IsNullOrWhiteSpace(value))
                return "invalidArrayKey";

            if (!items.TryAdd(value, (index, item)))
                duplicate = true;
        }
        return duplicate ? "duplicateArrayKey" : null;
    }
}
