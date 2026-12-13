using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace InfraSpecKit.Core;

internal sealed partial class YamlReader(string yaml)
{
    private readonly Parser parser = new(new StringReader(yaml));
    private readonly Dictionary<string, Mark> marks = new(StringComparer.Ordinal);

    public Mark? Position(string path) => marks.TryGetValue(path, out var mark) ? mark : null;

    public JsonNode? Read()
    {
        parser.Consume<StreamStart>();
        parser.Consume<DocumentStart>();
        var root = ReadNode("", 0);
        parser.Consume<DocumentEnd>();
        if (!parser.Accept<StreamEnd>(out _))
            throw Unsupported("", "Only one YAML document is allowed.");
        return root;
    }

    private JsonNode? ReadNode(string path, int depth)
    {
        var node = RequireNode(path);
        marks.TryAdd(path, node.Start);

        if (node is Scalar scalar)
        {
            parser.MoveNext();
            return Value(scalar);
        }

        if (depth >= 64)
            throw Unsupported(path, "Maximum nesting depth is 64.");

        if (parser.TryConsume<MappingStart>(out _))
        {
            var map = new JsonObject();
            while (!parser.TryConsume<MappingEnd>(out _))
            {
                if (RequireNode(path) is not Scalar key || key.Value == "<<" ||
                    Value(key) is not JsonValue value || !value.TryGetValue<string>(out _))
                    throw Unsupported(path, "Use string keys without YAML merges.");

                string child = Child(path, key.Value);
                if (map.ContainsKey(key.Value))
                    throw new InputError("ISK102", child, key.Start, "Duplicate mapping key.");

                marks.Add(child, key.Start);
                parser.MoveNext();
                map.Add(key.Value, ReadNode(child, depth + 1));
            }
            return map;
        }

        try
        {
            parser.Consume<SequenceStart>();
        }
        catch (InvalidOperationException) when (node is SequenceStart)
        {
            // The scanner can fail while advancing past '[' in an unterminated flow sequence.
            throw new InputError("ISK101", path, node.Start, "Invalid YAML sequence.");
        }
        var array = new JsonArray();
        while (!parser.TryConsume<SequenceEnd>(out _))
            array.Add(ReadNode($"{path}/{array.Count}", depth + 1));
        return array;
    }

    private NodeEvent RequireNode(string path)
    {
        if (parser.Current is AnchorAlias)
            throw Unsupported(path, "YAML aliases are unsupported.");
        var node = parser.Require<NodeEvent>();
        if (!node.Tag.IsEmpty || !node.Anchor.IsEmpty)
            throw Unsupported(path, "Explicit tags and anchors are unsupported.");
        return node;
    }

    private InputError Unsupported(string path, string message) =>
        new("ISK103", path, parser.Current!.Start, message);

    internal static string Child(string path, string key) =>
        path + "/" + key.Replace("~", "~0").Replace("/", "~1");

    private static JsonNode? Value(Scalar scalar)
    {
        if (scalar.Style != ScalarStyle.Plain)
            return JsonValue.Create(scalar.Value);

        return scalar.Value switch
        {
            "" or "~" or "null" or "Null" or "NULL" => null,
            "true" or "True" or "TRUE" => JsonValue.Create(true),
            "false" or "False" or "FALSE" => JsonValue.Create(false),
            var text when Number().IsMatch(text) => JsonNode.Parse(text),
            var text => JsonValue.Create(text)
        };
    }

    [GeneratedRegex(@"\A-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?\z", RegexOptions.NonBacktracking)]
    private static partial Regex Number();
}

internal sealed class InputError(string code, string path, Mark mark, string message) : Exception(message)
{
    public Diagnostic ToDiagnostic(string file) => new(code, file, Message, path, mark.Line, mark.Column);
}
