using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Path;

namespace InfraSpecKit.Core;

internal sealed class ResourceComparison(string resourceId, List<ConfigurationCheck> checks)
{
    public void Compare(JsonElement resource, JsonElement actual)
    {
        CompareValue(resource.GetProperty("expected"), actual, "");
        if (!resource.TryGetProperty("assertions", out var assertions))
            return;

        var root = JsonNode.Parse(actual.GetRawText());
        foreach (var assertion in assertions.EnumerateArray())
            CheckExists(assertion, root);
    }

    private void CompareValue(JsonElement expected, JsonElement actual, string path, bool hideChildren = false)
    {
        void Record(CheckStatus status, string reason) =>
            checks.Add(new(resourceId, Redaction.Text(path), null, status, reason));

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
                    string pointer = hideChildren ? path : YamlReader.Child(path, property.Name);
                    CompareValue(property.Value, child, pointer, hideChildren || Redaction.HideChildren(expected, property.Name));
                }
                break;
            case JsonValueKind.Array:
                if (expected.GetArrayLength() != actual.GetArrayLength())
                    Record(CheckStatus.FAIL, "lengthMismatch");
                else if (expected.GetArrayLength() == 0)
                    Record(CheckStatus.PASS, "match");
                int index = 0;
                foreach (var (item, observed) in expected.EnumerateArray().Zip(actual.EnumerateArray()))
                    CompareValue(item, observed, hideChildren ? path : $"{path}/{index++}", hideChildren);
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

    private void CheckExists(JsonElement assertion, JsonNode? root)
    {
        string id = Redaction.Text(assertion.GetProperty("id").GetString()!);
        string path = assertion.GetProperty("path").GetString()!;
        void Record(CheckStatus status, string reason) =>
            checks.Add(new(resourceId, status == CheckStatus.ERROR ? "" : Redaction.AssertionPath(path), id, status, reason));

        try
        {
            // Limit each step to a child selection. No filters, functions or recursive expansion.
            if (path.Length > 1024 || !JsonPath.TryParse(path, out var query) ||
                query.Segments.Length > 64 || query.Segments.Any(segment => segment.IsRecursive ||
                    segment.Selectors.Length != 1 ||
                    segment.Selectors[0] is not (NameSelector or IndexSelector or WildcardSelector)))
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
