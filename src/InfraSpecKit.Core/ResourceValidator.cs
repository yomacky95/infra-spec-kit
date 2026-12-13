using System.Text.Json;

namespace InfraSpecKit.Core;

internal sealed class ResourceValidator(
    YamlReader reader, string file, string resourcePath, string id, List<Diagnostic> errors)
{
    private readonly HashSet<string> protectedPaths = new(StringComparer.Ordinal);

    public void Error(string code, string message, string suffix,
        string? expected = null, string? actual = null)
    {
        string path = resourcePath + suffix;
        string parent = path;
        while (reader.Position(parent) is null && parent.Length > 0)
            parent = parent[..parent.LastIndexOf('/')];
        var mark = reader.Position(parent);
        if (suffix.StartsWith("/expected/", StringComparison.Ordinal))
            path = resourcePath + "/expected" + Redaction.Pointer(suffix["/expected".Length..], protectedPaths.Contains);
        errors.Add(new(code, file, message, path, mark?.Line, mark?.Column, id, expected, actual));
    }

    public IReadOnlyList<string> ValidateExpected(JsonElement expected, Catalog? catalog, bool strict)
    {
        var unregistered = new List<string>();
        var missing = new HashSet<string>(StringComparer.Ordinal);
        if (catalog is not null)
        {
            foreach (string path in catalog.Properties.Keys.Concat(catalog.Policy.Keys))
                if (catalog.IsSensitive(path))
                    protectedPaths.Add(path);
            foreach (var (path, rule) in catalog.Policy)
                if (rule.TryGetProperty("required", out var required) && required.GetBoolean())
                    missing.Add(path);
        }

        Visit(expected, "");
        foreach (string path in missing.Order(StringComparer.Ordinal))
            Error("ISK404", "Required design property is missing.", "/expected" + path, "present", "missing");
        return unregistered;

        void Visit(JsonElement value, string path)
        {
            missing.Remove(path);
            bool registered = false;
            if (catalog is not null)
            {
                if (catalog.Properties.TryGetValue(path, out var property))
                {
                    registered = true;
                    string type = property.GetProperty("type").GetString()!;
                    if (!Catalog.MatchesType(value, type))
                        Error("ISK402", $"Expected {type}, found {StrictJson.TypeName(value)}.",
                            "/expected" + path, type, StrictJson.TypeName(value));
                    else if (property.TryGetProperty("allowedValues", out var allowed) && !Contains(allowed, value))
                        Error("ISK403", "Value is outside the catalog's allowed set.", "/expected" + path);
                }
                if (catalog.Policy.TryGetValue(path, out var policy)
                    && policy.TryGetProperty("forbiddenValues", out var forbidden) && Contains(forbidden, value))
                    Error("ISK405", "Value is forbidden by organization policy.", "/expected" + path);
            }

            // A container's own constraints and its descendants' constraints are independent.
            if (value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Any())
            {
                foreach (var property in value.EnumerateObject())
                {
                    string child = YamlReader.Child(path, property.Name);
                    if (Redaction.HideChildren(value, property.Name))
                        protectedPaths.Add(child);
                    Visit(property.Value, child);
                }
                return;
            }
            if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0)
            {
                int index = 0;
                foreach (var item in value.EnumerateArray())
                    Visit(item, $"{path}/{index++}");
                return;
            }

            if (registered)
                return;
            if (value.ValueKind is JsonValueKind.Object or JsonValueKind.Array && catalog is not null
                && catalog.Properties.Keys.Any(p => p.StartsWith(path + "/", StringComparison.Ordinal)))
                return;
            unregistered.Add(Redaction.Pointer(path, protectedPaths.Contains));
            if (strict && catalog is not null)
                Error("ISK406", "Property is not registered in the API catalog.", "/expected" + path);
        }
    }

    private static bool Contains(JsonElement values, JsonElement value) =>
        values.EnumerateArray().Any(item => JsonElement.DeepEquals(item, value));
}
