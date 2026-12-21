using System.Text.Json;

namespace InfraSpecKit.Core;

// Only resource identity and scope cross the collection boundary. Keep expected values here.
public sealed class ResourceTest
{
    private readonly JsonElement definition;
    private readonly JsonElement scope;

    private ResourceTest(JsonElement resource, JsonElement target, JsonElement metadata)
    {
        definition = resource;
        Target = target;
        Project = metadata.GetProperty("project").GetString()!;
        Environment = metadata.GetProperty("environment").GetString()!;
        scope = target.TryGetProperty("scope", out var fields) ? fields : target;
        Provider = target.GetProperty("provider").GetString()!;
    }

    public string Provider { get; }
    internal JsonElement Definition => definition;
    internal JsonElement Target { get; }
    internal string Project { get; }
    internal string Environment { get; }
    public string Id => definition.GetProperty("id").GetString()!;
    public string Name => definition.GetProperty("name").GetString()!;
    public string Type => definition.GetProperty("type").GetString()!;
    public string ApiVersion => definition.GetProperty("apiVersion").GetString()!;
    public string? ScopeValue(string key) => scope.TryGetProperty(key, out var field) ? field.GetString() : null;

    public static IReadOnlyList<ResourceTest>? Prepare(string yaml) => Prepare(yaml, out _);

    internal static IReadOnlyList<ResourceTest>? Prepare(string yaml, out ValidationResult validation)
    {
        validation = SpecificationValidator.ReadForComparison(yaml, out var design);
        if (!validation.Valid)
            return null;

        var targets = design.TryGetProperty("targets", out var items)
            ? items.EnumerateArray().ToDictionary(t => t.GetProperty("id").GetString()!, StringComparer.Ordinal)
            : null;
        return design.GetProperty("resources").EnumerateArray().Select(resource =>
            new ResourceTest(resource, targets is null ? design.GetProperty("target")
                : targets[resource.GetProperty("target").GetString()!], design.GetProperty("metadata"))).ToArray();
    }

    internal IEnumerable<string> AssertionPaths()
    {
        if (definition.TryGetProperty("assertions", out var assertions))
            foreach (var assertion in assertions.EnumerateArray())
                yield return assertion.GetProperty("path").GetString()!;
    }

    public ComparisonResult Error(string reason) =>
        new([new(Redaction.Text(Id), "", null, CheckStatus.ERROR, reason)]);

    public ComparisonResult Compare(JsonElement actual)
    {
        if (actual.ValueKind != JsonValueKind.Object)
            return Error("invalidResource");
        var checks = new List<ConfigurationCheck>();
        new ResourceComparison(Redaction.Text(Id), definition, checks).Compare(actual);
        return new(checks);
    }
}
