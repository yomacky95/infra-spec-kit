using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class DisclosureTests
{
    private const string Design = """
        version: "1.0"
        metadata: {project: test, environment: demo}
        target: {provider: azure, subscriptionId: sample, resourceGroup: example}
        resources:
          - id: 'token=hidden-id'
            name: demo
            type: Example.Provider/widgets
            apiVersion: "2099-01-01"
            expected:
              password: {hidden-child: true}
              pairs: [{name: apiKey, value: {hidden-field: null}}]
              internal: {hidden-custom: bad}
              'a/b~': false
            assertions:
              - {id: verify, path: '$.password.hidden', operator: exists}
        """;

    private const string Definition = """
        formatVersion: "1.0"
        catalogVersion: "2026.12"
        provider: azure
        resourceType: Example.Provider/widgets
        apiVersion: "2099-01-01"
        properties:
          - path: /internal/hidden-custom
            type: integer
        policy:
          - path: /internal
            sensitive: true
          - path: /internal/hidden-required
            required: true
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProtectsDiagnosticsWithoutSkippingTypeOrRequiredChecks(bool strict)
    {
        var result = SpecificationValidator.Validate(Design, "token=hidden-file",
            [new CatalogSource("token=hidden-catalog", Definition)], strict: strict);
        var coverage = Assert.Single(result.Catalogs!).UnregisteredPaths;
        Assert.Equal(["/password", "/pairs/0/name", "/pairs/0/value", "/a~1b~0"], coverage);
        Assert.Contains(result.Diagnostics, d => d.Code == "ISK402" && d.Path == "/resources/0/expected/internal");
        Assert.Contains(result.Diagnostics, d => d.Code == "ISK404" && d.Path == "/resources/0/expected/internal");
        Assert.Equal(strict ? 4 : 0, result.Diagnostics.Count(d => d.Code == "ISK406"));
        Assert.All(result.Diagnostics, d => Assert.NotNull(d.Line));
        var json = JsonSerializer.SerializeToElement(result, JsonSerializerOptions.Web);
        var schema = JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.schema.json")));
        Assert.True(schema.Evaluate(json).IsValid);
        Assert.DoesNotContain("hidden", json.GetRawText());
    }

    [Fact]
    public void InvalidYamlDoesNotExposeNestedSecretNames()
    {
        var result = SpecificationValidator.Validate(Design.Replace("hidden-child: true", "hidden-child: true, hidden-child: false"), "demo");
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal("ISK102", error.Code);
        Assert.Equal("/resources/0/expected/password", error.Path);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("json")]
    public void DiagnosticStreamsAndTestSpecificationProtectTheSameInput(string format)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            string file = Path.Combine(dir.FullName, "design.yaml");
            string catalog = Path.Combine(dir.FullName, "catalog.yaml");
            string output = Path.Combine(dir.FullName, "tests.html");
            File.WriteAllText(file, Design);
            File.WriteAllText(catalog, Definition);
            using var log = new StringWriter();
            Assert.Equal(1, Program.Run(["validate", file, "--catalog", catalog, "--strict", "--format", format], log, log));
            Assert.Contains("ISK402", log.ToString());
            Assert.DoesNotContain("hidden", log.ToString());
            // Use a valid catalog so the report can be rendered.
            File.WriteAllText(catalog, Definition.Replace("type: integer", "type: string").Replace("required: true", "required: false"));
            Assert.Equal(0, Program.Run(["render", file, "--catalog", catalog, "--format", "test-spec", "--output", output], log, log));
            string html = File.ReadAllText(output);
            Assert.DoesNotContain("hidden", log.ToString());
            Assert.DoesNotContain("hidden-", html);
            Assert.DoesNotContain("$.password.hidden", html);
            Assert.Contains("[MASKED]", html);
        }
        finally { dir.Delete(true); }
    }
}
