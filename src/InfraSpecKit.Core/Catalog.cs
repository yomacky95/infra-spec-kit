using System.Text.Json;
using Json.Schema;

namespace InfraSpecKit.Core;

public sealed record CatalogSource(string File, string Yaml);

internal sealed record CatalogKey(string Provider, string ResourceType, string ApiVersion)
{
    // Keep the index for the corresponding catalog match in the validation result.
    public static IEnumerable<IGrouping<CatalogKey, (int Index, DesignResource Resource)>> Groups(Design design) =>
        design.Resources.Select((resource, index) => (Index: index, Resource: resource))
            .GroupBy(item => new CatalogKey(item.Resource.Target?.Provider ?? design.Provider,
                item.Resource.Type, item.Resource.ApiVersion))
            .OrderBy(g => g.Key.Provider, StringComparer.Ordinal)
            .ThenBy(g => g.Key.ResourceType, StringComparer.Ordinal)
            .ThenBy(g => g.Key.ApiVersion, StringComparer.Ordinal);
}

internal sealed record Catalog(
    CatalogKey Key, string Version, string File, string? ResourceLabel,
    IReadOnlyDictionary<string, JsonElement> Properties,
    IReadOnlyDictionary<string, JsonElement> Display,
    IReadOnlyDictionary<string, JsonElement> Policy)
{
    private static readonly YamlSchema Schema = new("catalog.schema.json");
    private static readonly JsonSchema Integer = JsonSchema.FromText("""{"type":"integer"}""",
        new BuildOptions { SchemaRegistry = new() });

    internal static bool MatchesType(JsonElement value, string type) =>
        type == "integer" ? Integer.Evaluate(value).IsValid : StrictJson.TypeName(value) == type;

    internal static string? DisplayName(JsonElement display) =>
        display.GetProperty("name").TryGetProperty("ja", out var name) ? Redaction.Text(name.GetString()!) : null;

    public bool IsSensitive(string path)
    {
        bool Marked(IReadOnlyDictionary<string, JsonElement> rules) =>
            rules.TryGetValue(path, out var rule) && rule.TryGetProperty("sensitive", out var flag) && flag.GetBoolean();
        return Marked(Properties) || Marked(Policy);
    }

    public static Catalog? Read(CatalogSource source, List<Diagnostic> errors)
    {
        var reader = new YamlReader(source.Yaml);
        var result = Schema.Validate(reader, source.File, out var root);
        if (!result.Valid)
        {
            errors.AddRange(result.Diagnostics);
            return null;
        }

        void Error(string code, string path, string message)
        {
            var mark = reader.Position(path);
            errors.Add(new(code, source.File, message, path, mark?.Line, mark?.Column));
        }

        Dictionary<string, JsonElement> Index(string section)
        {
            var entries = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            if (!root.TryGetProperty(section, out var items))
                return entries;

            int index = 0;
            foreach (var item in items.EnumerateArray())
            {
                string location = $"/{section}/{index++}";
                if (!entries.TryAdd(item.GetProperty("path").GetString()!, item))
                    Error("ISK301", location + "/path", "Duplicate path in catalog section.");

                if (item.TryGetProperty("valueLabels", out var labels))
                {
                    var seen = new List<JsonElement>();
                    foreach (var pair in labels.EnumerateArray())
                    {
                        var value = pair.GetProperty("value");
                        if (value.ValueKind is JsonValueKind.Object or JsonValueKind.Array ||
                            seen.Any(v => JsonElement.DeepEquals(v, value)))
                            Error("ISK307", $"{location}/valueLabels/{seen.Count}/value",
                                "Each display value must be a distinct scalar.");
                        seen.Add(value);
                    }
                }

                if (item.TryGetProperty("allowedValues", out var values))
                {
                    string type = item.GetProperty("type").GetString()!;
                    int i = 0;
                    foreach (var value in values.EnumerateArray())
                    {
                        if (!MatchesType(value, type))
                            Error("ISK302", $"{location}/allowedValues/{i}", "Allowed value conflicts with declared type.");
                        i++;
                    }
                }
            }
            return entries;
        }

        var key = new CatalogKey(root.GetProperty("provider").GetString()!,
            root.GetProperty("resourceType").GetString()!, root.GetProperty("apiVersion").GetString()!);
        return new(key, root.GetProperty("catalogVersion").GetString()!, source.File,
            root.TryGetProperty("resourceLabel", out var label) ? label.GetString() : null,
            Index("properties"), Index("display"), Index("policy"));
    }
}
