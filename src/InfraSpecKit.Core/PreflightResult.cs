namespace InfraSpecKit.Core;

public sealed record PreflightDiagnostic(string Code, string? Path = null, long? Line = null, long? Column = null);

public sealed record PreflightResult(string Status, int AssertionsChecked, IReadOnlyList<PreflightDiagnostic> Diagnostics)
{
    public string Scope => "design";
    public bool TestExecuted => false;

    public static PreflightResult Check(string yaml)
    {
        var resources = ResourceTest.Prepare(yaml, out var validation);
        if (resources is null)
        {
            // Only missing-field pointers are built entirely from schema keys and array indices.
            var errors = validation.Diagnostics
                .Select(d => new PreflightDiagnostic(d.Code, d.Code == "ISK201" ? d.Path : null, d.Line, d.Column))
                .OrderBy(d => d.Line).ThenBy(d => d.Column).ThenBy(d => d.Code, StringComparer.Ordinal)
                .ThenBy(d => d.Path, StringComparer.Ordinal);
            return new("invalid", 0, errors.ToArray());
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
        return new(diagnostics.Count == 0 ? "ready" : "invalid", count, diagnostics);
    }
}
