using System.Text.Json;

namespace InfraSpecKit.Core;

// A proof of outcome reproduction, not a claim about the origin of either input.
public sealed class ReplayedRun
{
    internal RecordedRun Run { get; }

    public ReplayedRun(RecordedRun run, string snapshot)
    {
        if (!run.MatchesSnapshot(snapshot))
            throw new InvalidDataException();
        Run = run;
    }
}

// Only design pointers leave this traversal. Never construct a reporting key from a member value.
internal static class ArrayAlignment
{
    internal static Dictionary<CheckKey, CheckKey> Match(RecordedRun before, RecordedRun after)
    {
        var pairs = new Dictionary<CheckKey, CheckKey>();
        var latest = after.Tests.ToDictionary(t => t.Id, StringComparer.Ordinal);
        foreach (var test in before.Tests)
        {
            if (!latest.TryGetValue(test.Id, out var next) || Redaction.IsProtectedIdentifier(test.Id) ||
                !ResultComparison.SameTarget(test, next))
                continue;
            var left = ArrayMatching.Read(test.Definition);
            var right = ArrayMatching.Read(next.Definition);
            if (left.Count == 0 || right.Count == 0)
                continue;
            Visit(test.Definition.GetProperty("expected"), next.Definition.GetProperty("expected"), "", "", false);

            void Visit(JsonElement a, JsonElement b, string oldPath, string path, bool matched)
            {
                if (a.ValueKind == JsonValueKind.Object && b.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in a.EnumerateObject())
                    {
                        if (b.TryGetProperty(field.Name, out var other) &&
                            !Redaction.HideChildren(a, field.Name) && !Redaction.HideChildren(b, field.Name))
                            Visit(field.Value, other, YamlReader.Child(oldPath, field.Name),
                                YamlReader.Child(path, field.Name), matched);
                    }
                    return;
                }

                if (a.ValueKind == JsonValueKind.Array && b.ValueKind == JsonValueKind.Array)
                {
                    // Every ancestor array must independently establish identity.
                    if (!left.TryGetValue(oldPath, out var key) || right.GetValueOrDefault(path) != key ||
                        Redaction.Key(key) || Redaction.IsProtectedIdentifier(key) ||
                        ArrayMatching.Index(a, key, out var previous) != null ||
                        ArrayMatching.Index(b, key, out var current) != null)
                        return;
                    foreach (var (value, old) in previous)
                    {
                        if (current.TryGetValue(value, out var item) && !Redaction.IsProtectedIdentifier(value) &&
                            !Redaction.HideChildren(old.Item, key) && !Redaction.HideChildren(item.Item, key))
                            Visit(old.Item, item.Item, $"{oldPath}/{old.Index}", $"{path}/{item.Index}", true);
                    }
                    return;
                }

                if (!matched || a.ValueKind is JsonValueKind.Array or JsonValueKind.Object ||
                    b.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
                    return;
                var from = new CheckKey(test.Id, oldPath, null);
                var to = new CheckKey(test.Id, path, null);
                if (before.Definitions.GetValueOrDefault(from)?.Blocker == "array" &&
                    after.Definitions.GetValueOrDefault(to)?.Blocker == "array")
                    pairs.Add(from, to);
            }
        }
        return pairs;
    }
}
