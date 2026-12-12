using System.Text.Json;

namespace InfraSpecKit.Core;

public static class SpecificationValidator
{
    private static readonly YamlSchema Schema = new("specification.schema.json");

    public static ValidationResult Validate(string yaml, string file) =>
        Validate(yaml, file, null);

    public static ValidationResult Validate(string yaml, string file,
        IEnumerable<CatalogSource>? catalogs, string? catalogVersion = null)
    {
        var result = Schema.Validate(new YamlReader(yaml), file, out var root);
        if (!result.Valid || (catalogs is null && catalogVersion is null))
            return result;

        var errors = new List<Diagnostic>();
        var definitions = new Dictionary<(CatalogKey Key, string Version), Catalog>();
        foreach (var source in catalogs ?? [])
        {
            var catalog = Catalog.Read(source, errors);
            if (catalog is null)
                continue;
            if (!definitions.TryAdd((catalog.Key, catalog.Version), catalog))
                errors.Add(new("ISK303", source.File, "Duplicate catalog for the same resource, API and catalog version."));
        }
        if (errors.Count > 0)
            return new(errors);
        if (definitions.Count == 0)
            return new([new("ISK304", file, "No catalog definitions supplied.")]);

        var selected = definitions.Values.Where(c => catalogVersion is null || c.Version == catalogVersion)
            .ToLookup(c => c.Key);
        if (selected.Count == 0)
            return new([new("ISK305", file, "Requested catalog version is unavailable.")]);

        var available = definitions.Keys.Select(k => k.Key).ToHashSet();
        var types = selected.Select(group => (group.Key.Provider, group.Key.ResourceType)).ToHashSet();
        var matches = new List<CatalogMatch>();
        string provider = root.GetProperty("target").GetProperty("provider").GetString()!;
        int index = 0;
        foreach (var resource in root.GetProperty("resources").EnumerateArray())
        {
            string path = $"/resources/{index++}";
            var key = new CatalogKey(provider, resource.GetProperty("type").GetString()!,
                resource.GetProperty("apiVersion").GetString()!);
            var candidates = selected[key];
            if (candidates.Count() > 1)
            {
                errors.Add(new("ISK306", file, "Multiple catalog versions match. Specify a catalog version.", path));
                continue;
            }

            var match = candidates.SingleOrDefault();
            if (match is null && available.Contains(key))
            {
                errors.Add(new("ISK305", file, "Requested catalog version is unavailable for this resource API.", path));
                continue;
            }
            string status = match is not null ? "matched"
                : types.Contains((provider, key.ResourceType)) ? "apiVersionMismatch" : "notFound";
            var paths = LeafPaths(resource.GetProperty("expected"), "")
                .Where(p => match is null || !match.Properties.ContainsKey(p)).ToArray();
            matches.Add(new(path, status, match?.File, match?.Version, paths));
        }
        return errors.Count == 0 ? new([]) { Catalogs = matches } : new(errors);
    }

    private static IEnumerable<string> LeafPaths(JsonElement value, string path)
    {
        if (value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Any())
        {
            foreach (var property in value.EnumerateObject())
                foreach (var child in LeafPaths(property.Value, YamlReader.Child(path, property.Name)))
                    yield return child;
        }
        else if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0)
        {
            int index = 0;
            foreach (var item in value.EnumerateArray())
                foreach (var child in LeafPaths(item, $"{path}/{index++}"))
                    yield return child;
        }
        else
            yield return path;
    }
}
