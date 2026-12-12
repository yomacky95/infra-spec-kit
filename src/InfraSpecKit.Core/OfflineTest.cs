using System.Text.Json;

namespace InfraSpecKit.Core;

public static class OfflineTest
{
    public static ComparisonResult Run(string yaml, string snapshot)
    {
        var resources = ResourceTest.Prepare(yaml);
        if (resources is null)
            return ComparisonResult.Error("invalidDesign");

        var ids = resources.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        var checks = new List<ConfigurationCheck>();
        try
        {
            using var document = StrictJson.Parse(snapshot);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                root.EnumerateObject().Any(p => p.Name is not ("resources" or "skipped")) ||
                !root.TryGetProperty("resources", out var data) || data.ValueKind != JsonValueKind.Object ||
                data.EnumerateObject().Any(p => !ids.Contains(p.Name)))
                return ComparisonResult.Error("invalidSnapshot");

            var skipped = new HashSet<string>(StringComparer.Ordinal);
            if (root.TryGetProperty("skipped", out var exclusions))
            {
                if (exclusions.ValueKind != JsonValueKind.Array)
                    return ComparisonResult.Error("invalidSnapshot");
                foreach (var item in exclusions.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } key ||
                        !ids.Contains(key) || data.TryGetProperty(key, out _) || !skipped.Add(key))
                        return ComparisonResult.Error("invalidSnapshot");
                }
            }

            foreach (var resource in resources)
            {
                string id = resource.Id;
                string label = Redaction.Text(id);
                if (skipped.Contains(id))
                    checks.Add(new(label, "", null, CheckStatus.SKIP, "excluded"));
                else if (!data.TryGetProperty(id, out var actual))
                    checks.Add(new(label, "", null, CheckStatus.ERROR, "missingResource"));
                else
                    checks.AddRange(resource.Compare(actual).Checks);
            }
        }
        catch (JsonException)
        {
            return ComparisonResult.Error("invalidSnapshot");
        }
        return new(checks);
    }
}
