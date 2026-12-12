using System.Text.Json;

namespace InfraSpecKit.Core;

public static class OfflineTest
{
    public static ComparisonResult Run(string yaml, string snapshot)
    {
        if (!SpecificationValidator.ReadForComparison(yaml, out var design).Valid)
            return ComparisonResult.Error("invalidDesign");

        var resources = design.GetProperty("resources").EnumerateArray().ToArray();
        var ids = resources.Select(r => r.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
        var checks = new List<ConfigurationCheck>();
        try
        {
            using var document = JsonDocument.Parse(snapshot, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = document.RootElement;
            CheckUnicode(root);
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
                string id = resource.GetProperty("id").GetString()!;
                string label = Redaction.Text(id);
                if (skipped.Contains(id))
                    checks.Add(new(label, "", null, CheckStatus.SKIP, "excluded"));
                else if (!data.TryGetProperty(id, out var actual))
                    checks.Add(new(label, "", null, CheckStatus.ERROR, "missingResource"));
                else if (actual.ValueKind != JsonValueKind.Object)
                    checks.Add(new(label, "", null, CheckStatus.ERROR, "invalidResource"));
                else
                    new ResourceComparison(label, checks).Compare(resource, actual);
            }
        }
        catch (JsonException)
        {
            return ComparisonResult.Error("invalidSnapshot");
        }
        return new(checks);
    }

    // JsonDocument defers decoding strings. Invalid surrogate escapes must fail even in unused data.
    private static void CheckUnicode(JsonElement value)
    {
        try
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    _ = value.GetString();
                    break;
                case JsonValueKind.Array:
                    foreach (var item in value.EnumerateArray())
                        CheckUnicode(item);
                    break;
                case JsonValueKind.Object:
                    foreach (var field in value.EnumerateObject())
                    {
                        _ = field.Name;
                        CheckUnicode(field.Value);
                    }
                    break;
            }
        }
        catch (InvalidOperationException)
        {
            throw new JsonException();
        }
    }
}
