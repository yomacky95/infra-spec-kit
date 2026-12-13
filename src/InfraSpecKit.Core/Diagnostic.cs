using System.Text.Json.Serialization;

namespace InfraSpecKit.Core;

public sealed record Diagnostic(
    string Code, string File, string Message, string Path = "",
    long? Line = null, long? Column = null, string? ResourceId = null,
    string? Expected = null, string? Actual = null, string? Suggestion = null)
{
    public string Severity => "error";
}

public sealed record ValidationResult(IReadOnlyList<Diagnostic> Diagnostics)
{
    public IReadOnlyList<Diagnostic> Diagnostics { get; init; } = Diagnostics.Select(d => d with
    {
        File = Redaction.Text(d.File),
        Path = Redaction.Pointer(d.Path),
        ResourceId = d.ResourceId is null ? null : Redaction.Text(d.ResourceId)
    }).ToArray();

    [JsonPropertyOrder(-1)]
    public bool Valid => Diagnostics.Count == 0;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogMatch>? Catalogs { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CatalogMode { get; init; }
}

public sealed record CatalogMatch(string Path, string Status, string? File,
    string? CatalogVersion, IReadOnlyList<string> UnregisteredPaths);
