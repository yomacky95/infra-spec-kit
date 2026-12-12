using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record Design(string Project, string Environment, string Description, string Provider,
    string ResourceGroup, IReadOnlyList<DesignResource> Resources)
{
    public IReadOnlyList<DesignTarget> Targets { get; init; } = [];
    public IReadOnlyList<DesignChange> ChangeHistory { get; init; } = [];
}

public sealed record DesignChange(string Date, string Revision, string Author, string Summary, string Details);

public sealed record DesignResource(string Id, string Name, string Type, string TypeLabel, string ApiVersion, string CatalogVersion,
    string Purpose, string Rationale, string Requirements, string Notes, IReadOnlyList<DesignParameter> Parameters,
    DesignTarget? Target = null)
{
    public IReadOnlyList<DesignAssertion> Assertions { get; init; } = [];
    public IReadOnlyList<string> RequirementIds { get; init; } = [];
}

public sealed record DesignAssertion(string Id, string Path, string Operator, string Description);

public sealed record DesignParameter(string Category, string Name, string Path, string Type, string Value,
    string DisplayValue, string Description, double Order)
{
    public bool IsMasked { get; init; }
}

// Only the protected projection crosses the reporting boundary.
internal static class DesignReader
{
    public static Design Read(JsonElement root, IReadOnlyList<Catalog?> catalogs,
        IReadOnlyDictionary<string, DesignTarget> targets)
    {
        var metadata = root.GetProperty("metadata");
        root.TryGetProperty("target", out var target);
        var resources = new List<DesignResource>();
        foreach (var item in root.GetProperty("resources").EnumerateArray())
        {
            var catalog = catalogs[resources.Count];
            item.TryGetProperty("design", out var design);
            string[] requirements = design.ValueKind == JsonValueKind.Object &&
                design.TryGetProperty("requirements", out var ids)
                ? ids.EnumerateArray().Select(id => Redaction.Text(id.GetString()!)).ToArray() : [];
            var parameters = new List<DesignParameter>();
            Collect(item.GetProperty("expected"), "", false, catalog, parameters);
            string type = Text(item, "type");
            resources.Add(new(Text(item, "id"), Text(item, "name"), type,
                Redaction.Text(catalog?.ResourceLabel ?? type), Text(item, "apiVersion"),
                Redaction.Text(catalog?.Version ?? ""), Text(design, "purpose"), Text(design, "rationale"), string.Join(", ", requirements),
                Text(design, "notes"), parameters.OrderBy(p => p.Order).ToArray(),
                item.TryGetProperty("target", out var reference) ? targets[reference.GetString()!] : null)
            {
                RequirementIds = requirements,
                Assertions = item.TryGetProperty("assertions", out var assertions)
                    ? assertions.EnumerateArray().Select(a => new DesignAssertion(Text(a, "id"),
                        Text(a, "path"), Text(a, "operator"), Text(a, "description"))).ToArray()
                    : []
            });
        }
        return new(Text(metadata, "project"), Text(metadata, "environment"), Text(metadata, "description"),
            Text(target, "provider"), Text(target, "resourceGroup"), resources)
        {
            Targets = targets.Values.ToArray(),
            ChangeHistory = root.TryGetProperty("changeHistory", out var history)
                ? history.EnumerateArray().Select(c => new DesignChange(Text(c, "date"), Text(c, "revision"),
                    Text(c, "author"), Text(c, "summary"), Text(c, "details")))
                    .OrderByDescending(c => c.Date, StringComparer.Ordinal).ToArray()
                : []
        };
    }

    private static void Collect(JsonElement value, string path, bool mask, Catalog? catalog, List<DesignParameter> rows)
    {
        mask |= catalog is not null && (Sensitive(catalog.Properties, path) || Sensitive(catalog.Policy, path));
        if (!mask && value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Any())
        {
            bool namedSecret = value.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
                && Redaction.Key(name.GetString()!);
            foreach (var field in value.EnumerateObject())
            {
                bool hide = Redaction.Key(field.Name) ||
                    (namedSecret && field.Name.Equals("value", StringComparison.OrdinalIgnoreCase));
                Collect(field.Value, YamlReader.Child(path, field.Name), hide, catalog, rows);
            }
            return;
        }
        if (!mask && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0)
        {
            int index = 0;
            foreach (var item in value.EnumerateArray())
                Collect(item, $"{path}/{index++}", false, catalog, rows);
            return;
        }

        string label = Redaction.Text(path);
        string category = "一般";
        string description = "";
        mask |= value.ValueKind == JsonValueKind.String && Redaction.IsSensitive(value.GetString()!);
        string text = mask ? Redaction.Mask : value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() is { Length: > 0 } s ? s : "\"\"",
            JsonValueKind.Object => "{}",
            JsonValueKind.Array => "[]",
            _ => value.GetRawText()
        };
        string shown = text;
        double order = double.MaxValue;
        if (catalog is not null && catalog.Display.TryGetValue(path, out var display))
        {
            label = Text(display.GetProperty("name"), "ja", label);
            category = Text(display, "category", category);
            description = Text(display, "description");
            // Never turn a masked value into a label, even when a catalog supplies one.
            if (text != Redaction.Mask && display.TryGetProperty("valueLabels", out var labels))
            {
                foreach (var pair in labels.EnumerateArray())
                    if (JsonElement.DeepEquals(pair.GetProperty("value"), value))
                    {
                        shown = Text(pair, "label");
                        description = Text(pair, "description", description);
                        break;
                    }
            }
            if (display.TryGetProperty("order", out var position))
                order = position.GetDouble();
        }
        rows.Add(new(category, label, Redaction.Text(path), Catalog.ValueType(value), text, shown, description, order)
        {
            IsMasked = mask
        });
    }

    private static bool Sensitive(IReadOnlyDictionary<string, JsonElement> rules, string path) =>
        rules.TryGetValue(path, out var rule) && rule.TryGetProperty("sensitive", out var flag) && flag.GetBoolean();

    private static string Text(JsonElement obj, string key, string fallback = "") =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var value)
            ? Redaction.Text(value.GetString()!) : fallback;
}
