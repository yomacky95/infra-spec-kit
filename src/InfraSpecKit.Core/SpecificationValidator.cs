using System.Globalization;
using System.Text.Json;

namespace InfraSpecKit.Core;

public static class SpecificationValidator
{
    private static readonly YamlSchema Schema = new("specification.schema.json");

    public static ValidationResult Validate(string yaml, string file) =>
        Validate(yaml, file, null);

    internal static ValidationResult ReadForComparison(string yaml, out JsonElement root) =>
        ValidateCore(yaml, "design.yaml", null, null, false, null, false, out root, out _, null);

    internal static ValidationResult ReadForReview(string yaml, IEnumerable<CatalogSource>? catalogs,
        string? version, out JsonElement root, Dictionary<string, Catalog> matches) =>
        ValidateCore(yaml, "design.yaml", catalogs, version, false, null, false, out root, out _, null, matches);

    public static ValidationResult Validate(string yaml, string file,
        IEnumerable<CatalogSource>? catalogs, string? catalogVersion = null, bool strict = false,
        IEnumerable<ProviderSource>? providers = null) =>
        ValidateCore(yaml, file, catalogs, catalogVersion, strict, providers, false, out _, out _, null);

    public static ValidationResult ReadDesign(string yaml, string file, out Design? design,
        IEnumerable<CatalogSource>? catalogs = null, string? catalogVersion = null, bool strict = false,
        IEnumerable<ProviderSource>? providers = null, bool includeScopeIds = false, string? baseline = null)
    {
        var resolved = new List<Catalog?>();
        var result = ValidateCore(yaml, file, catalogs, catalogVersion, strict, providers, includeScopeIds,
            out var root, out var targets, resolved);
        design = result.Valid ? DesignReader.Read(root, resolved, targets!) : null;
        if (design is null || baseline is null)
            return result;

        var old = ReadForComparison(baseline, out var previous);
        if (!old.Valid)
        {
            design = null;
            return new(old.Diagnostics.Select(d => d with { File = "baseline.yaml" }).ToArray());
        }
        var origins = new Dictionary<DesignDifference, ChangeOrigin>(ReferenceEqualityComparer.Instance);
        var plan = ReviewPlan.Build(root, previous, origins: origins);
        if (plan is null)
        {
            design = null;
            return new([new("ISK401", file, "Ambiguous protected resource IDs across designs.")]);
        }
        design = design with { Review = DesignReview.Create(design, plan, origins, resolved, result.Catalogs) };
        return result;
    }

    private static ValidationResult ValidateCore(string yaml, string file, IEnumerable<CatalogSource>? catalogs,
        string? catalogVersion, bool strict, IEnumerable<ProviderSource>? providers, bool includeScopeIds,
        out JsonElement root, out Dictionary<string, DesignTarget>? targets, List<Catalog?>? resolved,
        Dictionary<string, Catalog>? reviewCatalogs = null)
    {
        targets = null;
        var reader = new YamlReader(yaml);
        var result = Schema.Validate(reader, file, out root);
        if (!result.Valid)
            return result;

        var errors = new List<Diagnostic>();
        targets = ManagementTargets.Read(root, reader, file, providers, includeScopeIds, errors);
        if (root.TryGetProperty("changeHistory", out var history))
        {
            int entry = 0;
            foreach (var change in history.EnumerateArray())
            {
                string path = $"/changeHistory/{entry++}/date";
                if (DateOnly.TryParseExact(change.GetProperty("date").GetString(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    continue;
                var mark = reader.Position(path);
                errors.Add(new("ISK204", file, "Invalid change date.", path, mark?.Line, mark?.Column,
                    Expected: "a calendar date in YYYY-MM-DD format", Actual: "string"));
            }
        }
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
        if (definitions.Count == 0 && (catalogs is not null || catalogVersion is not null || strict))
            return new([new("ISK304", file, "No catalog definitions supplied.")]);

        var selected = definitions.Values.Where(c => catalogVersion is null || c.Version == catalogVersion)
            .ToLookup(c => c.Key);
        if (catalogVersion is not null && selected.Count == 0)
            return new([new("ISK305", file, "Requested catalog version is unavailable.")]);

        var available = definitions.Keys.Select(k => k.Key).ToHashSet();
        var types = selected.Select(group => (group.Key.Provider, group.Key.ResourceType)).ToHashSet();
        var matches = new List<CatalogMatch>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        string? legacyProvider = root.TryGetProperty("target", out var legacy)
            ? legacy.GetProperty("provider").GetString() : null;
        int index = 0;
        foreach (var resource in root.GetProperty("resources").EnumerateArray())
        {
            string path = $"/resources/{index++}";
            string id = resource.GetProperty("id").GetString()!;
            var validator = new ResourceValidator(reader, file, path, id, errors);
            if (!ids.Add(id))
                validator.Error("ISK401", "Duplicate resource ID.", "/id");
            int previousErrors = errors.Count;
            ArrayMatching.Validate(resource, validator);
            if (errors.Count != previousErrors)
                continue;
            string? provider = legacyProvider;
            if (provider is null)
            {
                if (!targets.TryGetValue(resource.GetProperty("target").GetString()!, out var target))
                {
                    validator.Error("ISK502", "Unknown management target.", "/target");
                    continue;
                }
                provider = target.Provider;
            }
            if (catalogs is null)
            {
                resolved?.Add(null);
                continue;
            }

            var key = new CatalogKey(provider, resource.GetProperty("type").GetString()!,
                resource.GetProperty("apiVersion").GetString()!);
            var candidates = selected[key];
            if (candidates.Count() > 1)
            {
                validator.Error("ISK306", "Multiple catalog versions match. Specify a catalog version.", "");
                continue;
            }

            var match = candidates.SingleOrDefault();
            if (match is null && available.Contains(key))
            {
                validator.Error("ISK305", "Requested catalog version is unavailable for this resource API.", "");
                continue;
            }

            bool knownType = types.Contains((provider, key.ResourceType));
            string status = match is not null ? "matched" : knownType ? "apiVersionMismatch" : "notFound";
            if (strict && match is null)
            {
                if (knownType)
                    validator.Error("ISK408", "No catalog matches the API version.", "/apiVersion");
                else
                    validator.Error("ISK407", "Resource type is not registered in the catalog.", "/type");
            }
            // Report labels require an unambiguous catalog, never a second verdict on the design.
            if (reviewCatalogs is not null)
            {
                if (match is not null)
                    reviewCatalogs[id] = match;
                continue;
            }
            resolved?.Add(match);
            var paths = validator.ValidateExpected(resource.GetProperty("expected"), match, strict);
            matches.Add(new(path, status, match is null ? null : Redaction.Text(match.File),
                match is null ? null : Redaction.Text(match.Version), paths));
        }

        return new(errors.OrderBy(d => d.Path, StringComparer.Ordinal)
            .ThenBy(d => d.Code, StringComparer.Ordinal).ToArray())
        {
            Catalogs = matches.Count == index ? matches : null,
            CatalogMode = catalogs is null ? null : strict ? "strict" : "partial"
        };
    }
}
