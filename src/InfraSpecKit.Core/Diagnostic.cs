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
    [JsonPropertyOrder(-1)]
    public bool Valid => Diagnostics.Count == 0;
}
