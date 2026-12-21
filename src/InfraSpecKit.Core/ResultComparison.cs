using System.Text.Json;

namespace InfraSpecKit.Core;

public sealed record RecordedOutcome(CheckStatus Status, string Reason);
public sealed record CheckChange(string Kind, string? ResourceId, string Path, string? AssertionId,
    RecordedOutcome? Before, RecordedOutcome? After, string? Reason);
public sealed record ChangeSummary(int NewFailures, int ContinuingFailures, int Resolved, int UnchangedPasses, int Incomparable);

public sealed record ResultComparison(string BeforeSource, string AfterSource, ChangeSummary Summary,
    IReadOnlyList<CheckChange> Changes)
{
    public static ResultComparison Compare(RecordedRun before, RecordedRun after,
        IReadOnlySet<string>? verifiedBindings = null)
    {
        var previous = before.Result.Checks.ToLookup(CheckKey.From);
        var current = after.Result.Checks.ToLookup(CheckKey.From);
        var changes = new List<CheckChange>();
        var targets = new Dictionary<string, string?>(StringComparer.Ordinal);

        foreach (var key in previous.Select(g => g.Key).Union(current.Select(g => g.Key))
            .OrderBy(k => k.ResourceId, StringComparer.Ordinal).ThenBy(k => k.Path, StringComparer.Ordinal)
            .ThenBy(k => k.AssertionId, StringComparer.Ordinal))
        {
            var left = previous[key];
            var right = current[key];
            if (left.Count() > 1 || right.Count() > 1)
            {
                // Preserve every observation without guessing which masked checks correspond.
                foreach (var item in left)
                    changes.Add(Change(key, item, null, "ambiguous"));
                foreach (var item in right)
                    changes.Add(Change(key, null, item, "ambiguous"));
                continue;
            }

            var old = left.SingleOrDefault();
            var next = right.SingleOrDefault();
            string? reason = Blocker(key, old, next);
            changes.Add(Change(key, old, next, reason));
        }

        int Count(string kind) => changes.Count(c => c.Kind == kind);
        return new(before.Source, after.Source, new(Count("newFailure"), Count("continuingFailure"),
            Count("resolved"), Count("unchangedPass"), Count("incomparable")), changes.AsReadOnly());

        string? Blocker(CheckKey key, ConfigurationCheck? old, ConfigurationCheck? next)
        {
            if (old?.Status is CheckStatus.ERROR or CheckStatus.SKIP ||
                next?.Status is CheckStatus.ERROR or CheckStatus.SKIP)
                return "notEvaluated";
            if (old is null || next is null)
                return old is null ? "noPreviousCheck" : "noCurrentCheck";
            if (before.Source != after.Source)
                return "sourceChanged";

            var a = before.Definitions[key];
            var b = after.Definitions[key];
            if (a.Blocker is not null || b.Blocker is not null)
                return a.Blocker ?? b.Blocker;
            if (!targets.TryGetValue(key.ResourceId!, out var reason))
            {
                if (!SameTarget(a.Resource, b.Resource))
                    reason = "targetChanged";
                else if (before.Source != "snapshot")
                    reason = verifiedBindings is null ? "unverifiedBinding"
                        : verifiedBindings.Contains(key.ResourceId!) ? null : "targetChanged";
                targets.Add(key.ResourceId!, reason);
            }
            if (reason is not null)
                return reason;
            return JsonElement.DeepEquals(a.Value, b.Value) ? null : "definitionChanged";
        }
    }

    private static bool SameTarget(ResourceTest a, ResourceTest b) =>
        a.Project == b.Project && a.Environment == b.Environment && a.Id == b.Id && a.Name == b.Name &&
        a.Type == b.Type && a.ApiVersion == b.ApiVersion && JsonElement.DeepEquals(a.Target, b.Target);

    private static CheckChange Change(CheckKey key, ConfigurationCheck? old, ConfigurationCheck? next, string? reason)
    {
        static RecordedOutcome? Outcome(ConfigurationCheck? check) =>
            check is null ? null : new(check.Status, check.Reason);
        string kind = reason is not null ? "incomparable" : (old!.Status, next!.Status) switch
        {
            (CheckStatus.PASS, CheckStatus.FAIL) => "newFailure",
            (CheckStatus.FAIL, CheckStatus.FAIL) => "continuingFailure",
            (CheckStatus.FAIL, CheckStatus.PASS) => "resolved",
            (CheckStatus.PASS, CheckStatus.PASS) => "unchangedPass",
            _ => throw new InvalidOperationException()
        };
        static string? Safe(string? label) =>
            label is not null && Redaction.IsProtectedIdentifier(label) ? Redaction.Mask : label;
        return new(kind, Safe(key.ResourceId), Safe(key.Path)!, Safe(key.AssertionId), Outcome(old), Outcome(next), reason);
    }
}
