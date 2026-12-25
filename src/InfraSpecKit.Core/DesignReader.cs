using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record Design(string Project, string Environment, string Description, string Provider,
    string ResourceGroup, IReadOnlyList<DesignResource> Resources)
{
    public IReadOnlyList<DesignTarget> Targets { get; init; } = [];
    public DesignReview? Review { get; init; }
    public IReadOnlyList<DesignChange> ChangeHistory { get; init; } = [];
}

public sealed record DesignChange(string Date, string Revision, string Author, string Summary, string Details);

public sealed record DesignResource(string Id, string Name, string Type, string TypeLabel, string ApiVersion, string CatalogVersion,
    string Purpose, string Rationale, string Requirements, string Notes, IReadOnlyList<DesignParameter> Parameters,
    DesignTarget? Target = null)
{
    public IReadOnlyList<DesignArrayRule> ArrayRules { get; init; } = [];
    public IReadOnlyList<DesignAssertion> Assertions { get; init; } = [];
    public IReadOnlyList<string> RequirementIds { get; init; } = [];
}

public sealed record DesignArrayRule(string Path, string Key);

public sealed record DesignAssertion(string Id, string Path, string Operator, string Description);

public sealed record DesignParameter(string Category, string Name, string Path, string Type, string Value,
    string DisplayValue, string Description, double Order)
{
    public bool IsMatchingKey { get; init; }
    public bool IsMasked { get; init; }
    internal bool HasDisplayEntry { get; init; }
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
            var reader = new ParameterReader(catalog, ArrayMatching.Read(item));
            reader.Collect(item.GetProperty("expected"), "", false);
            string type = Text(item, "type");
            resources.Add(new(Text(item, "id"), Text(item, "name"), type,
                Redaction.Text(catalog?.ResourceLabel ?? type), Text(item, "apiVersion"),
                Redaction.Text(catalog?.Version ?? ""), Text(design, "purpose"), Text(design, "rationale"), string.Join(", ", requirements),
                Text(design, "notes"), reader.Parameters.OrderBy(p => p.Order).ToArray(),
                item.TryGetProperty("target", out var reference) ? targets[reference.GetString()!] : null)
            {
                ArrayRules = reader.Rules,
                RequirementIds = requirements,
                Assertions = item.TryGetProperty("assertions", out var assertions)
                    ? assertions.EnumerateArray().Select(a => new DesignAssertion(Text(a, "id"),
                        Redaction.AssertionPath(Text(a, "path")), Text(a, "operator"), Text(a, "description"))).ToArray()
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

    private sealed class ParameterReader(Catalog? catalog, IReadOnlyDictionary<string, string> arrayKeys)
    {
        public List<DesignParameter> Parameters { get; } = [];
        public List<DesignArrayRule> Rules { get; } = [];

        public void Collect(JsonElement value, string path, bool mask, string? parentKey = null, bool isKey = false)
        {
            mask |= isKey || catalog?.IsSensitive(path) == true;
            // Never project raw rule paths through a protected parent, including name/value pairs.
            string? itemKey = null;
            if (mask && !isKey && arrayKeys.Keys.Any(p => p == path || p.StartsWith(path + "/", StringComparison.Ordinal)))
                Rules.Add(new(Redaction.Text(path) + "/" + Redaction.Mask, Redaction.Mask));
            else if (!mask && value.ValueKind == JsonValueKind.Array && arrayKeys.TryGetValue(path, out itemKey))
                Rules.Add(new(Redaction.Text(path), Redaction.Text(itemKey)));
            if (!mask && value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Any())
            {
                foreach (var field in value.EnumerateObject())
                {
                    bool hide = Redaction.HideChildren(value, field.Name);
                    Collect(field.Value, YamlReader.Child(path, field.Name), hide, isKey: field.Name == parentKey);
                }
                return;
            }
            if (!mask && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0)
            {
                int index = 0;
                foreach (var item in value.EnumerateArray())
                    Collect(item, $"{path}/{index++}", false, itemKey);
                return;
            }

            AddParameter(value, path, mask, isKey);
        }

        private void AddParameter(JsonElement value, string path, bool mask, bool isKey)
        {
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
            bool hasDisplayEntry = false;
            if (catalog is not null && catalog.Display.TryGetValue(path, out var display))
            {
                hasDisplayEntry = true;
                label = Catalog.DisplayName(display) ?? label;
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
            Parameters.Add(new(category, label, Redaction.Text(path), StrictJson.TypeName(value), text, shown, description, order)
            {
                IsMatchingKey = isKey,
                IsMasked = mask,
                HasDisplayEntry = hasDisplayEntry
            });
        }
    }

    private static string Text(JsonElement obj, string key, string fallback = "") =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var value)
            ? Redaction.Text(value.GetString()!) : fallback;
}
