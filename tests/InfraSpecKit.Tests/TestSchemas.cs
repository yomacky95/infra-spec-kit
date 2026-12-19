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

        if (name == "evidence")
            Read("test-result.schema.json");
        return Read($"{name}.schema.json");
    }
}
