using System.Text.Json;
using Json.Path;
using Json.Schema;

namespace InfraSpecKit.Core;

// Only the reporting projection is serialized. A run also holds the local design, never the response.
public sealed class RecordedRun
{
    private static readonly JsonSchema Evidence = LoadSchema();

    private RecordedRun(string source, IReadOnlyList<ResourceTest> tests, ComparisonResult result)
    {
        Source = source;
        Tests = tests;
        Result = result;
    }

    public string Source { get; }
    public IReadOnlyList<ResourceTest> Tests { get; }
    public CheckStatus Status => Result.Status;
    public CheckSummary Summary => Result.Summary;
    internal ComparisonResult Result { get; }
    internal Dictionary<CheckKey, CheckDefinition> Definitions { get; } = [];

    // Reproduce only the recorded outcomes. Equal outcomes do not identify the original inputs.
    public bool MatchesSnapshot(string snapshot)
    {
        if (Source != "snapshot" || Result.Status == CheckStatus.ERROR)
            return false;

        var replay = OfflineTest.Run(Tests, snapshot);
        if (replay.Summary != Result.Summary)
            return false;

        // A masked path can appear more than once. Compare full records with multiplicity,
        // without assigning an identity to individual occurrences.
        var remaining = Result.Checks.CountBy(check => check).ToDictionary();
        foreach (var check in replay.Checks)
        {
            if (!remaining.TryGetValue(check, out int count))
                return false;
            if (count == 1)
                remaining.Remove(check);
            else
                remaining[check] = count - 1;
        }
        return remaining.Count == 0;
    }

    private static JsonSchema LoadSchema()
    {
        var options = new BuildOptions { SchemaRegistry = new() };
        JsonSchema Read(string file)
        {
            using var stream = typeof(RecordedRun).Assembly.GetManifestResourceStream(file)!;
            return JsonSchema.Build(JsonSerializer.Deserialize<JsonElement>(stream), options,
                new Uri($"https://example.invalid/{file}"));
        }
        Read("test-result.schema.json");
        return Read("evidence.schema.json");
    }

    public static RecordedRun Read(string yaml, string evidence)
    {
        var tests = ResourceTest.Prepare(yaml) ?? throw new InvalidDataException();
        using var document = StrictJson.Parse(evidence);
        var root = document.RootElement;
        if (!Evidence.Evaluate(root).IsValid || root.GetProperty("source").GetString() == "design")
            throw new InvalidDataException();

        var result = root.GetProperty("result");
        var checks = result.GetProperty("checks").Deserialize<List<ConfigurationCheck>>(JsonSerializerOptions.Web)!;
        var computed = new ComparisonResult(checks);
        if (computed.Status.ToString() != result.GetProperty("status").GetString() ||
            computed.Summary != result.GetProperty("summary").Deserialize<CheckSummary>(JsonSerializerOptions.Web))
            throw new InvalidDataException();

        var run = new RecordedRun(root.GetProperty("source").GetString()!, tests, computed);
        run.Bind(root.GetProperty("design"));
        return run;
    }

    private void Bind(JsonElement design)
    {
        var resources = design.GetProperty("resources").Deserialize<ReviewResource[]>(JsonSerializerOptions.Web)!
            .ToDictionary(r => r.ResourceId, StringComparer.Ordinal);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var test in Tests)
        {
            var id = Redaction.Text(test.Id);
            if (!ids.Add(id) || !resources.TryGetValue(id, out var entry) || entry.Requirements is null ||
                !entry.Requirements.SequenceEqual(ReviewPlan.Requirements(test.Definition)!))
                throw new InvalidDataException();
            Index(test, id);
        }
        // A test with --baseline can also list resources removed from the current design.
        if (ids.Count != resources.Values.Count(r => r.Requirements is not null))
            throw new InvalidDataException();

        var observed = new HashSet<string>(StringComparer.Ordinal);
        var unavailable = new HashSet<string>(StringComparer.Ordinal);
        foreach (var check in Result.Checks)
        {
            if (!ValidOutcome(check))
                throw new InvalidDataException();
            if (check.ResourceId is null)
            {
                if (Result.Checks.Count != 1 || check.Status != CheckStatus.ERROR ||
                    check.AssertionId is not null || check.Path != "")
                    throw new InvalidDataException();
                return;
            }
            // A whole-resource failure or exclusion replaces, never supplements, its checks.
            bool first = observed.Add(check.ResourceId);
            if (check.Path == "" && check.AssertionId is null)
                unavailable.Add(check.ResourceId);
            if ((!first && unavailable.Contains(check.ResourceId)) || !Definitions.ContainsKey(CheckKey.From(check)))
                throw new InvalidDataException();
        }
        if (!observed.SetEquals(ids))
            throw new InvalidDataException();
    }

    private void Index(ResourceTest test, string id)
    {
        void Add(string path, string? assertion, JsonElement value, string? blocker, bool keyed = false)
        {
            var key = new CheckKey(id, path, assertion);
            if (Redaction.IsProtectedIdentifier(id) || Redaction.IsProtectedIdentifier(path) ||
                assertion is not null && Redaction.IsProtectedIdentifier(assertion))
                blocker = "protected";
            if (!Definitions.TryAdd(key, new(test, value, blocker, keyed)))
                Definitions[key] = new(test, default, "ambiguous");
        }

        var rules = ArrayMatching.Read(test.Definition);
        void Visit(JsonElement value, string path, bool array, bool keyed = false)
        {
            array |= value.ValueKind == JsonValueKind.Array;
            Add(Redaction.Text(path), null, value, array ? "array" : null, keyed);
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in value.EnumerateObject())
                {
                    var child = YamlReader.Child(path, field.Name);
                    if (Redaction.HideChildren(value, field.Name))
                        Add(Redaction.Text(child), null, default, "protected");
                    else
                        Visit(field.Value, child, array, keyed);
                }
            }
            else if (value.ValueKind == JsonValueKind.Array)
            {
                foreach (var (i, child) in value.EnumerateArray().Index())
                    Visit(child, $"{path}/{i}", true, keyed || rules.ContainsKey(path));
            }
        }

        Visit(test.Definition.GetProperty("expected"), "", false);
        if (!test.Definition.TryGetProperty("assertions", out var assertions))
            return;
        foreach (var assertion in assertions.EnumerateArray())
        {
            var name = Redaction.Text(assertion.GetProperty("id").GetString()!);
            var path = Redaction.AssertionPath(assertion.GetProperty("path").GetString()!);
            // An index or wildcard does not identify a stable array member.
            var query = ResourceComparison.ParseAssertionPath(path);
            var stable = query is not null && query.Segments.All(segment => segment.Selectors[0] is NameSelector);
            Add(path, name, assertion.GetProperty("operator"), stable ? null : "array");
            Add("", name, default, "notEvaluated");
        }
    }

    private static bool ValidOutcome(ConfigurationCheck check) => check.Status switch
    {
        CheckStatus.PASS => check.Reason == (check.AssertionId is null ? "match" : "exists") && check.Path != "",
        CheckStatus.FAIL => check.Path != "" && (check.AssertionId is not null ? check.Reason == "notFound"
            : check.Reason is "missingProperty" or "typeMismatch" or "valueMismatch" or "lengthMismatch"
                or "missingArrayItem" or "unexpectedArrayItem"),
        CheckStatus.SKIP => check.Reason == "excluded" && check.Path == "" && check.AssertionId is null,
        _ => check.Reason is "invalidArrayKey" or "duplicateArrayKey" or "missingResource" or "invalidResource"
            or "invalidOrUnsupportedPath" or "evaluationFailed" or "invalidDesign" or "invalidSnapshot"
            or "inputReadFailed" or "comparisonFailed" or "invalidBindings" or "authenticationFailed"
            or "accessDenied" or "resourceNotFound" or "throttled" or "collectionFailed" or "collectionTimeout"
            or "invalidResponse" or "invalidReviewDesign" or "reportFailed"
    };
}

internal readonly record struct CheckKey(string? ResourceId, string Path, string? AssertionId)
{
    public static CheckKey From(ConfigurationCheck check) => new(check.ResourceId, check.Path, check.AssertionId);
}

internal sealed record CheckDefinition(ResourceTest Resource, JsonElement Value, string? Blocker, bool Keyed = false);
