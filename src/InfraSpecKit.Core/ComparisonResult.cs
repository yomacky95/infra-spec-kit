using System.Text.Json.Serialization;

namespace InfraSpecKit.Core;

[JsonConverter(typeof(JsonStringEnumConverter<CheckStatus>))]
public enum CheckStatus { PASS, FAIL, ERROR, SKIP }

public sealed record ConfigurationCheck(string? ResourceId, string Path, string? AssertionId,
    CheckStatus Status, string Reason);

public sealed record CheckSummary(int Pass, int Fail, int Error, int Skip);

public sealed class ComparisonResult
{
    public CheckStatus Status { get; }
    public CheckSummary Summary { get; }
    public IReadOnlyList<ConfigurationCheck> Checks { get; }

    internal ComparisonResult(List<ConfigurationCheck> checks)
    {
        if (checks.Count == 0)
            throw new ArgumentException("At least one check is required.", nameof(checks));

        Checks = checks.AsReadOnly();
        Summary = new(checks.Count(c => c.Status == CheckStatus.PASS),
            checks.Count(c => c.Status == CheckStatus.FAIL),
            checks.Count(c => c.Status == CheckStatus.ERROR),
            checks.Count(c => c.Status == CheckStatus.SKIP));
        Status = Summary.Error > 0 ? CheckStatus.ERROR : Summary.Fail > 0 ? CheckStatus.FAIL
            : Summary.Skip > 0 ? CheckStatus.SKIP : CheckStatus.PASS;
    }

    public static ComparisonResult Error(string reason) =>
        new([new(null, "", null, CheckStatus.ERROR, reason)]);

    public static ComparisonResult Combine(IEnumerable<ComparisonResult> results) =>
        new(results.SelectMany(r => r.Checks).ToList());
}
