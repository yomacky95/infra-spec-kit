using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public class ResourceValidationTests
{
    private const string Header = """
        version: "1.0"
        metadata: {project: Example, environment: test}
        target: {provider: azure, subscriptionId: example, resourceGroup: rg-example}
        resources:
        """;

    private const string CatalogHeader = """
        formatVersion: "1.0"
        catalogVersion: "1"
        provider: azure
        resourceType: Example/items
        apiVersion: v1
        """;

    private static string Resource(string expected, string id = "item", string type = "Example/items", string api = "v1") =>
        $"""

          - id: {id}
            type: {type}
            apiVersion: {api}
            name: example
            expected: {expected}
        """;

    private static CatalogSource Definition(string rules) => new("catalog.yaml", CatalogHeader + "\n" + rules);

    private static ValidationResult Check(string expected, string rules, bool strict = false) =>
        SpecificationValidator.Validate(Header + Resource(expected), "input.yaml", [Definition(rules)], strict: strict);

    [Theory]
    [InlineData("0", "integer")]
    [InlineData("1.0", "integer")]
    [InlineData("1.25", "number")]
    [InlineData("false", "boolean")]
    [InlineData("''", "string")]
    [InlineData("null", "null")]
    [InlineData("[]", "array")]
    [InlineData("{}", "object")]
    public void RequiredMeansPresentEvenForEmptyValues(string value, string type)
    {
        var result = Check($"{{x: {value}}}", $$"""
            properties: [{path: /x, type: '{{type}}'}]
            policy: [{path: /x, required: true}]
            """, true);
        Assert.Empty(result.Diagnostics);
        Assert.Empty(Assert.Single(result.Catalogs!).UnregisteredPaths);
    }

    [Theory]
    [InlineData("null", "ISK402", "null")]
    [InlineData("false", "ISK402", "boolean")]
    [InlineData("''", "ISK402", "string")]
    [InlineData("'0'", "ISK402", "string")]
    [InlineData("1.25", "ISK402", "number")]
    [InlineData("1", "ISK403", null)]
    [InlineData("0", "ISK405", null)]
    public void DistinguishesTypeAllowedSetAndForbiddenValue(string value, string code, string? actual)
    {
        var result = Check($"{{x: {value}}}", """
            properties: [{path: /x, type: integer, allowedValues: [0, 2]}]
            policy: [{path: /x, required: true, forbiddenValues: [0.0]}]
            """);
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal(code, error.Code);
        Assert.Equal(actual, error.Actual);
        Assert.Equal("/resources/0/expected/x", error.Path);
        Assert.Equal("item", error.ResourceId);
        Assert.Equal("input.yaml", error.File);
        Assert.True(error.Line > 0 && error.Column > 0);
        Assert.Equal("matched", Assert.Single(result.Catalogs!).Status);
    }

    [Fact]
    public void MissingRequiredPathUsesNearestParentAndDoesNotRejectAnEmptyParent()
    {
        var error = Assert.Single(Check("{nested: {}}", """
            properties: [{path: /nested/items/0/value, type: string}]
            policy: [{path: /nested/items/0/value, required: true}]
            """, true).Diagnostics);
        Assert.Equal("ISK404", error.Code);
        Assert.Equal("/resources/0/expected/nested/items/0/value", error.Path);
        Assert.Equal("missing", error.Actual);
        Assert.Equal(9, error.Line);
        Assert.Equal(16, error.Column);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResourceIdsAreUniqueAcrossTypesAndCaseSensitive(bool useCatalog)
    {
        string yaml = Header + Resource("{x: 1}") + Resource("{x: 2}", "Item")
            + Resource("{x: 3}", "item", "Example/other");
        var result = SpecificationValidator.Validate(yaml, "spec.yaml",
            useCatalog ? [Definition("properties: [{path: /x, type: number}]")] : null);
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal("ISK401", error.Code);
        Assert.Equal("/resources/2/id", error.Path);
        Assert.Equal("item", error.ResourceId);
    }

    [Fact]
    public void PolicyAloneCanRejectValuesWithoutRegisteringAnApiPath()
    {
        var result = Check("{x: false, y: 0, z: null}", """
            properties: [{path: /optional, type: string}]
            policy:
              - {path: /x, forbiddenValues: [0, null]}
              - {path: /y, forbiddenValues: [false, '0']}
              - {path: /z, forbiddenValues: [null]}
              - {path: /absent, required: false}
            """);
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal("ISK405", error.Code);
        Assert.Equal("/resources/0/expected/z", error.Path);
        Assert.Equal(["/x", "/y", "/z"], Assert.Single(result.Catalogs!).UnregisteredPaths);
    }

    [Fact]
    public void StrictChecksEscapedPathsAndArrayIndicesWithoutRejectingContainers()
    {
        const string rules = """
            properties:
              - {path: /a~1b~0/0/x, type: boolean}
              - {path: /a~1b~0/1, type: string}
            policy: [{path: /a~1b~0/0/x, required: true}]
            """;
        const string data = "{a/b~: [{x: true}, word, {unknown: null}]}";
        var partial = Check(data, rules);
        Assert.True(partial.Valid);
        Assert.Equal(["/a~1b~0/2/unknown"], Assert.Single(partial.Catalogs!).UnregisteredPaths);
        var strict = Check(data, rules, true);
        var error = Assert.Single(strict.Diagnostics);
        Assert.Equal("ISK406", error.Code);
        Assert.Equal("/resources/0/expected/a~1b~0/2/unknown", error.Path);
        Assert.Equal("strict", strict.CatalogMode);
    }

    [Fact]
    public void ComparesWholeContainersAndIndependentlyValidatesChildren()
    {
        const string rules = """
            properties:
              - {path: /obj, type: object, allowedValues: [{a: 1, b: 2}]}
              - {path: /obj/a, type: integer}
              - {path: /obj/b, type: integer}
              - {path: /items, type: array, allowedValues: [[0, 1]]}
            """;
        var result = Check("{obj: {b: 2.0, a: 1}, items: [1, 0]}", rules);
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal("ISK403", error.Code);
        Assert.Equal("/resources/0/expected/items", error.Path);
        Assert.Equal(["/items/0", "/items/1"], Assert.Single(result.Catalogs!).UnregisteredPaths);
        var invalid = Check("{obj: {a: false, b: 2}}", rules);
        Assert.Equal(["ISK403", "ISK402"], invalid.Diagnostics.Select(d => d.Code));
    }

    [Fact]
    public void StrictReportsOneErrorPerUnknownTypeOrApiAndNeverAppliesUnmatchedPolicy()
    {
        string yaml = Header + Resource("{x: 1}") + Resource("{x: 2}", "other", "Example/other")
            + Resource("{x: 3}", "wrong-api", api: "v2");
        CatalogSource[] catalogs = [Definition("""
            properties: [{path: /x, type: integer}]
            policy: [{path: /x, forbiddenValues: [2, 3]}]
            """)];
        Assert.True(SpecificationValidator.Validate(yaml, "spec.yaml", catalogs).Valid);
        var result = SpecificationValidator.Validate(yaml, "spec.yaml", catalogs, strict: true);
        Assert.Equal(["ISK407", "ISK408"], result.Diagnostics.Select(d => d.Code));
        Assert.Equal(["/resources/1/type", "/resources/2/apiVersion"], result.Diagnostics.Select(d => d.Path));
        Assert.Equal(["matched", "notFound", "apiVersionMismatch"], result.Catalogs!.Select(m => m.Status));
    }
}
