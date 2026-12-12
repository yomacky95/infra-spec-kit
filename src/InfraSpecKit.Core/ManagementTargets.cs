using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record ScopeField(string Label, string Value, double Order);

public sealed record DesignTarget(string Id, string Name, string Provider, string ProviderName,
    IReadOnlyList<ScopeField> Fields);

public sealed record ProviderSource(string File, string Yaml);

internal static class ManagementTargets
{
    private static readonly YamlSchema Schema = new("provider.schema.json");

    private sealed record Field(string Key, string Label, double Order, bool Visible);
    private sealed record Display(string Name, Field[] Fields);

    private static readonly Dictionary<string, Display> Defaults = LoadDefaults();

    private static Dictionary<string, Display> LoadDefaults()
    {
        var assembly = typeof(ManagementTargets).Assembly;
        var result = new Dictionary<string, Display>(StringComparer.Ordinal);
        var errors = new List<Diagnostic>();
        foreach (string file in assembly.GetManifestResourceNames().Where(f => f.EndsWith(".yaml", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(file)!);
            ReadDisplay(new(file, reader.ReadToEnd()), result, errors, builtIn: true);
        }
        if (errors.Count != 0)
            throw new InvalidDataException("Invalid embedded provider display definition.");
        return result;
    }

    private static void ReadDisplay(ProviderSource source, Dictionary<string, Display> displays,
        List<Diagnostic> errors, bool builtIn = false)
    {
        var reader = new YamlReader(source.Yaml);
        var result = Schema.Validate(reader, source.File, out var definition);
        if (!result.Valid)
        {
            errors.AddRange(result.Diagnostics);
            return;
        }
        string provider = definition.GetProperty("provider").GetString()!;
        var fields = new List<Field>();
        foreach (var item in definition.GetProperty("scopeFields").EnumerateArray())
        {
            string key = item.GetProperty("key").GetString()!;
            string label = Redaction.Text(item.GetProperty("label").GetString()!);
            if (fields.Any(f => f.Key == key || f.Label == label) ||
                (!builtIn && !Defaults[provider].Fields.Any(f => f.Key == key)))
            {
                string path = $"/scopeFields/{fields.Count}";
                var mark = reader.Position(path);
                errors.Add(new("ISK503", source.File, "Unknown scope field or duplicate key or label.",
                    path, mark?.Line, mark?.Column));
                return;
            }
            fields.Add(new(key, label, item.GetProperty("order").GetDouble(),
                !item.TryGetProperty("visibleByDefault", out var visible) || visible.GetBoolean()));
        }
        var display = new Display(Redaction.Text(definition.GetProperty("displayName").GetString()!),
            fields.OrderBy(f => f.Order).ToArray());
        if (!displays.TryAdd(provider, display))
            errors.Add(new("ISK503", source.File, "Duplicate provider display definition.", "/provider"));
    }

    public static Dictionary<string, DesignTarget> Read(JsonElement root, YamlReader reader, string file,
        IEnumerable<ProviderSource>? providers, bool includeScopeIds, List<Diagnostic> errors)
    {
        var displays = new Dictionary<string, Display>(StringComparer.Ordinal);
        foreach (var source in providers ?? [])
            ReadDisplay(source, displays, errors);
        if (providers is not null && displays.Count == 0 && errors.Count == 0)
            errors.Add(new("ISK503", file, "No provider display definitions supplied."));

        var targets = new Dictionary<string, DesignTarget>(StringComparer.Ordinal);
        if (errors.Count > 0)
            return targets;
        if (!root.TryGetProperty("targets", out var items))
        {
            if (providers is not null || includeScopeIds)
                errors.Add(new("ISK503", file, "Provider display options require specification 1.1.", "/version"));
            return targets;
        }

        int index = 0;
        foreach (var target in items.EnumerateArray())
        {
            string path = $"/targets/{index++}/id";
            string id = target.GetProperty("id").GetString()!;
            string provider = target.GetProperty("provider").GetString()!;
            var display = displays.GetValueOrDefault(provider, Defaults[provider]);
            var scope = target.GetProperty("scope");
            var fields = new List<ScopeField>();
            foreach (var field in display.Fields)
            {
                // Display overrides cannot grant permission to disclose identifiers.
                bool identifier = field.Key.EndsWith("Id", StringComparison.Ordinal);
                if (!(identifier ? includeScopeIds : field.Visible) || !scope.TryGetProperty(field.Key, out var value))
                    continue;
                fields.Add(new(field.Label, Redaction.Key(field.Key) ? Redaction.Mask : Redaction.Text(value.GetString()!),
                    field.Order));
            }

            string name = Redaction.Text(target.GetProperty("name").GetString()!);
            if (!targets.TryAdd(id, new(Redaction.Text(id), name, provider, display.Name, fields)))
            {
                var mark = reader.Position(path);
                errors.Add(new("ISK501", file, "Duplicate management target ID.", path, mark?.Line, mark?.Column));
            }
        }
        return targets;
    }
}
