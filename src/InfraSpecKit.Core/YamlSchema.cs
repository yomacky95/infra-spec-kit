using System.Text.Json;
using Json.Pointer;
using Json.Schema;
using YamlDotNet.Core;

namespace InfraSpecKit.Core;

internal sealed class YamlSchema
{
    private readonly JsonElement definition;
    private readonly JsonSchema schema;

    public YamlSchema(string name)
    {
        using var stream = typeof(YamlSchema).Assembly.GetManifestResourceStream(name)!;
        definition = JsonSerializer.Deserialize<JsonElement>(stream);
        schema = JsonSchema.Build(definition);
    }

    public ValidationResult Validate(YamlReader reader, string file, out JsonElement document)
    {
        document = default;
        JsonElement root;
        try
        {
            root = JsonSerializer.SerializeToElement(reader.Read());
        }
        catch (InputError error)
        {
            return new([error.ToDiagnostic(file)]);
        }
        catch (YamlException error)
        {
            return new([new("ISK101", file, "Invalid YAML syntax.",
                Line: error.Start.Line, Column: error.Start.Column)]);
        }

        var result = schema.Evaluate(root, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid)
        {
            document = root;
            return new([]);
        }

        var errors = new List<Diagnostic>();
        foreach (var failure in result.Details ?? [])
        {
            if (failure.IsValid || failure.Errors is not { Count: > 0 })
                continue;

            string path = failure.InstanceLocation.ToString();
            var mark = reader.Position(path);
            var value = failure.InstanceLocation.Evaluate(root)!.Value;
            string actual = value.ValueKind switch
            {
                JsonValueKind.True or JsonValueKind.False => "boolean",
                _ => value.ValueKind.ToString().ToLowerInvariant()
            };

            Diagnostic Error(string code, string message, string? expected = null, string? suggestion = null) =>
                new(code, file, message, path, mark?.Line, mark?.Column, ResourceId(root, path),
                    expected, actual, suggestion);

            if (failure.EvaluationPath.ToString().EndsWith("/additionalProperties", StringComparison.Ordinal))
            {
                errors.Add(Error("ISK202", "Unknown property.", suggestion: "Remove or rename this key."));
                continue;
            }

            // The same instance path can have different constraints under then/else.
            // A failed predicate only selects a branch, it isn't an input error.
            string evaluation = failure.EvaluationPath.ToString();
            if (evaluation.Contains("/if/", StringComparison.Ordinal) || evaluation.EndsWith("/if", StringComparison.Ordinal))
                continue;
            var schema = ResolveSchema(failure.EvaluationPath);
            if (schema.ValueKind == JsonValueKind.False)
            {
                errors.Add(Error("ISK202", "Property is not allowed for this version."));
                continue;
            }
            if (failure.Errors.ContainsKey("type"))
            {
                string type = schema.GetProperty("type").GetString()!;
                errors.Add(Error("ISK203", $"Expected {type}, found {actual}.", type));
                continue;
            }

            foreach (string keyword in failure.Errors.Keys)
            {
                if (keyword == "required")
                {
                    foreach (var property in schema.GetProperty("required").EnumerateArray())
                    {
                        string name = property.GetString()!;
                        if (!value.TryGetProperty(name, out _))
                            errors.Add(Error("ISK201", "Required property is missing.", "present",
                                $"Add {name}.") with
                            { Path = YamlReader.Child(path, name), Actual = "missing" });
                    }
                    continue;
                }

                string constraint = keyword switch
                {
                    "const" => schema.GetProperty(keyword).GetString()!,
                    "enum" => string.Join(", ", schema.GetProperty(keyword).EnumerateArray().Select(v => v.GetString())),
                    "minItems" => "at least one item",
                    "maxLength" => $"at most {schema.GetProperty(keyword).GetInt32()} characters",
                    "minProperties" => schema.GetProperty(keyword).GetInt32() == 1
                        ? "at least one property" : "at least two properties",
                    "pattern" => schema.GetProperty(keyword).GetString()!,
                    _ => keyword
                };
                errors.Add(Error("ISK204", $"Constraint failed ({keyword}).", constraint));
            }
        }

        if (errors.Count == 0)
            errors.Add(new("ISK204", file, "Document failed schema validation."));
        return new(errors.OrderBy(d => d.Path, StringComparer.Ordinal)
            .ThenBy(d => d.Code, StringComparer.Ordinal).ToArray());
    }

    private JsonElement ResolveSchema(JsonPointer path)
    {
        var node = definition;
        for (int i = 0; i < path.SegmentCount; i++)
        {
            string key = path[i].ToString();
            // JsonSchema.Net reports /items/items for homogeneous array elements.
            if (key == "items" && i > 0 && path[i - 1].ToString() == "items" && !node.TryGetProperty(key, out _))
                continue;
            node = node.GetProperty(key);
            if (key == "$ref")
                node = JsonPointer.Parse(node.GetString()!).Evaluate(definition)!.Value;
        }
        return node;
    }

    private static string? ResourceId(JsonElement root, string path)
    {
        var parts = path.Split('/');
        if (parts.Length < 3 || parts[1] != "resources" || !int.TryParse(parts[2], out int index))
            return null;
        var resource = root.GetProperty("resources")[index];
        return resource.ValueKind == JsonValueKind.Object && resource.TryGetProperty("id", out var id)
            && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
    }
}
