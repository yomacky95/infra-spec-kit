using System.Text.Json.Serialization;

namespace InfraSpecKit.Core;

public sealed record PreflightDiagnostic(string Code, string? Path = null, long? Line = null, long? Column = null);

public sealed record PreflightResult(string Status, int AssertionsChecked, IReadOnlyList<PreflightDiagnostic> Diagnostics)
{
    public string Scope { get; init; } = "design";
    public bool TestExecuted => false;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? NotChecked { get; init; }

    public static PreflightResult Check(string yaml) => Check(yaml, null);

    public static PreflightResult Check(string yaml, string? snapshot) => Check(yaml, snapshot, out _);

    public static PreflightResult CheckDesign(string yaml, out IReadOnlyList<ResourceTest>? resources) =>
        Check(yaml, null, out resources);

    private static PreflightResult Check(string yaml, string? snapshot, out IReadOnlyList<ResourceTest>? resources)
    {
        string scope = snapshot is null ? "design" : "snapshot";
        resources = ResourceTest.Prepare(yaml, out var validation);
        if (resources is null)
        {
            // Only missing-field pointers are built entirely from schema keys and array indices.
            var errors = validation.Diagnostics
                .Select(d => new PreflightDiagnostic(d.Code, d.Code == "ISK201" ? d.Path : null, d.Line, d.Column))
                .OrderBy(d => d.Line).ThenBy(d => d.Column).ThenBy(d => d.Code, StringComparer.Ordinal)
                .ThenBy(d => d.Path, StringComparer.Ordinal);
            return new("invalid", 0, errors.ToArray()) { Scope = scope };
        }

        var diagnostics = new List<PreflightDiagnostic>();
        int count = 0;
        for (int i = 0; i < resources.Count; i++)
        {
            int index = 0;
            foreach (string path in resources[i].AssertionPaths())
            {
                if (ResourceComparison.ParseAssertionPath(path) is null)
                    diagnostics.Add(new("invalidOrUnsupportedPath", $"/resources/{i}/assertions/{index}/path"));
                index++;
                count++;
            }
        }
        if (snapshot is not null)
            CheckSnapshot(resources, snapshot, diagnostics);
        string status = diagnostics.Count == 0 ? "ready"
            : diagnostics.All(d => d.Code == "excluded") ? "incomplete" : "invalid";
        return new(status, count, diagnostics) { Scope = scope };
    }

    private static void CheckSnapshot(IReadOnlyList<ResourceTest> resources, string snapshot,
        List<PreflightDiagnostic> diagnostics)
    {
        using var document = StrictJson.TryParse(snapshot, out bool duplicateKeys);
        if (document is null)
        {
            diagnostics.Add(new(duplicateKeys ? "duplicateKey" : "invalidJson"));
            return;
        }

        var bindings = SnapshotBindings.Bind(resources, document.RootElement);
        foreach (var (code, index) in bindings.Errors)
            diagnostics.Add(new(code, index is null ? null : $"/resources/{index}"));
        for (int i = 0; i < bindings.Entries.Count; i++)
            if (bindings.Entries[i].Reason is { } reason)
                diagnostics.Add(new(reason, $"/resources/{i}"));
    }
}
