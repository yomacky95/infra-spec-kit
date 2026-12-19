using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Path;

namespace InfraSpecKit.Core;

internal sealed class ResourceComparison(string resourceId, JsonElement resource, List<ConfigurationCheck> checks)
{
    private readonly Dictionary<string, string> arrayKeys = ArrayMatching.Read(resource);

    public void Compare(JsonElement actual)
    {
        CompareValue(resource.GetProperty("expected"), actual, "");
        if (!resource.TryGetProperty("assertions", out var assertions))
            return;

        var root = JsonNode.Parse(actual.GetRawText());
        foreach (var assertion in assertions.EnumerateArray())
            CheckExists(assertion, root);
    }

    private void CompareValue(JsonElement expected, JsonElement actual, string path, string? hiddenPath = null)
    {
        void Record(CheckStatus status, string reason) =>
            checks.Add(new(resourceId, Redaction.Text(hiddenPath ?? path), null, status, reason));

        if (actual.ValueKind == JsonValueKind.Undefined)
        {
            Record(CheckStatus.FAIL, "missingProperty");
            return;
        }
        if (StrictJson.TypeName(expected) != StrictJson.TypeName(actual))
        {
            Record(CheckStatus.FAIL, "typeMismatch");
            return;
        }

        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                // An empty map declares only the presence of an object.
                if (!expected.EnumerateObject().Any())
                    Record(CheckStatus.PASS, "match");
                foreach (var property in expected.EnumerateObject())
                {
                    actual.TryGetProperty(property.Name, out var child);
                    string pointer = YamlReader.Child(path, property.Name);
                    CompareValue(property.Value, child, pointer,
                        hiddenPath ?? (Redaction.HideChildren(expected, property.Name) ? pointer : null));
                }
                break;
            case JsonValueKind.Array:
                if (arrayKeys.TryGetValue(path, out var key))
                {
                    CompareByKey(expected, actual, key, path, hiddenPath);
                    break;
                }
                if (expected.GetArrayLength() != actual.GetArrayLength())
                    Record(CheckStatus.FAIL, "lengthMismatch");
                else if (expected.GetArrayLength() == 0)
                    Record(CheckStatus.PASS, "match");
                int index = 0;
                foreach (var (item, observed) in expected.EnumerateArray().Zip(actual.EnumerateArray()))
                    CompareValue(item, observed, $"{path}/{index++}", hiddenPath);
                break;
            default:
                // Compare JSON numbers without a round-trip through binary floating point.
                if (JsonElement.DeepEquals(expected, actual))
                    Record(CheckStatus.PASS, "match");
                else
                    Record(CheckStatus.FAIL, "valueMismatch");
                break;
        }
    }

    private void CompareByKey(JsonElement expected, JsonElement actual, string key, string path, string? hiddenPath)
    {
        void Record(string pointer, CheckStatus status, string reason) =>
            checks.Add(new(resourceId, Redaction.Text(hiddenPath ?? pointer), null, status, reason));

        string? error = ArrayMatching.Index(actual, key, out var observed);
        if (error is not null)
        {
            Record(path, CheckStatus.ERROR, error);
            return;
        }

        // Design order defines result order and paths. Never expose an observed index or a key value.
        int index = 0;
        foreach (var item in expected.EnumerateArray())
        {
            string pointer = $"{path}/{index++}";
            if (observed.Remove(item.GetProperty(key).GetString()!, out var match))
                CompareValue(item, match.Item, pointer, hiddenPath);
            else
                Record(pointer, CheckStatus.FAIL, "missingArrayItem");
        }
        if (observed.Count > 0)
            Record(path, CheckStatus.FAIL, "unexpectedArrayItem");
        else if (index == 0)
            Record(path, CheckStatus.PASS, "match");
    }

    internal static JsonPath? ParseAssertionPath(string path)
    {
        // Limit each step to a child selection. No filters, functions or recursive expansion.
        if (path.Length > 1024 || !JsonPath.TryParse(path, out var query) ||
            query.Segments.Length > 64 || query.Segments.Any(segment => segment.IsRecursive ||
                segment.Selectors.Length != 1 ||
                segment.Selectors[0] is not (NameSelector or IndexSelector or WildcardSelector)))
            return null;
        return query;
    }

    private void CheckExists(JsonElement assertion, JsonNode? root)
    {
        string id = Redaction.Text(assertion.GetProperty("id").GetString()!);
        string path = assertion.GetProperty("path").GetString()!;
        void Record(CheckStatus status, string reason) =>
            checks.Add(new(resourceId, status == CheckStatus.ERROR ? "" : Redaction.AssertionPath(path), id, status, reason));

        try
        {
            var query = ParseAssertionPath(path);
            if (query is null)
            {
                Record(CheckStatus.ERROR, "invalidOrUnsupportedPath");
                return;
            }

            // Presence includes a matching JSON null.
            if (query.Evaluate(root).Matches.Any())
                Record(CheckStatus.PASS, "exists");
            else
                Record(CheckStatus.FAIL, "notFound");
        }
        catch (Exception)
        {
            // Parser and evaluator messages may include input data.
            Record(CheckStatus.ERROR, "evaluationFailed");
        }
    }
}
