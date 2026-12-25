using Json.Schema;

namespace InfraSpecKit.Tests;

internal static class TestSchemas
{
    public static JsonSchema Load(string name)
    {
        // Keep a document and its relative references together, isolated from other test collections.
        var options = new BuildOptions { SchemaRegistry = new() };
        JsonSchema Read(string file) => JsonSchema.FromFile(Path.Combine(AppContext.BaseDirectory, file),
            options, new Uri($"https://example.invalid/{file}"));

        if (name is "evidence" or "result-history")
            Read("test-result.schema.json");
        if (name == "result-history")
        {
            Read("result-comparison.schema.json");
            Read("keyed-comparison.schema.json");
        }
        return Read($"{name}.schema.json");
    }
}
