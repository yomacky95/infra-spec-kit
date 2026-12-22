using System.Text.Json;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public class ValidationTests
{
    private static ValidationResult Validate(string yaml) => SpecificationValidator.Validate(yaml, "spec.yaml");

    [Theory]
    [InlineData("", "ISK101")]
    [InlineData("# comment", "ISK101")]
    [InlineData("resources: [", "ISK101")]
    [InlineData("location: [\nsku:\n  name: Standard_ZRS", "ISK101")]
    [InlineData("---\n{}\n---\n{}", "ISK103")]
    [InlineData("item: &ref 1", "ISK103")]
    [InlineData("item: *ref", "ISK103")]
    [InlineData("item: !!str 1", "ISK103")]
    [InlineData("<<: {a: b}", "ISK103")]
    [InlineData("true: a", "ISK103")]
    [InlineData("[a, b]: 1", "ISK103")]
    [InlineData("{a: b}: 1", "ISK103")]
    [InlineData("item: &ref [a, b]", "ISK103")]
    public void RejectsMalformedOrUnsupportedDocuments(string yaml, string code)
    {
        var error = Assert.Single(Validate(yaml).Diagnostics);
        Assert.Equal(code, error.Code);
        Assert.True(error.Line >= 1);
        Assert.True(error.Column >= 1);
    }

    [Fact]
    public void DuplicateUsesSecondKeyPositionAndEscapesPointer()
    {
        var error = Assert.Single(Validate("resources:\n  - expected:\n      a/b~: 0\n      'a/b~': false").Diagnostics);
        Assert.Equal("ISK102", error.Code);
        Assert.Equal("/resources/0/expected/a~1b~0", error.Path);
        Assert.Equal(4, error.Line);
        Assert.Equal(7, error.Column);
    }

    [Fact]
    public void PreservesScalarDistinctionsAndArrayOrder()
    {
        var node = new YamlReader("""
            values: [null, ~, false, 0, "", 'false', "0", "null", YES, 012, -1.3e4, True]
            omitted:
            literal: |
              false
            subscription: ${AZURE_SUBSCRIPTION_ID}
            """).Read();
        var root = JsonSerializer.SerializeToElement(node);
        Assert.Equal("""[null,null,false,0,"","false","0","null","YES","012",-1.3e4,true]""",
            root.GetProperty("values").GetRawText());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("omitted").ValueKind);
        Assert.False(root.TryGetProperty("missing", out _));
        Assert.Equal("false", root.GetProperty("literal").GetString()!.TrimEnd());
        Assert.Equal("${AZURE_SUBSCRIPTION_ID}", root.GetProperty("subscription").GetString());
    }

    [Fact]
    public void LimitsNestingBeforeSerialization()
    {
        static string Nested(int depth) => new string('[', depth) + "0" + new string(']', depth);
        Assert.Equal("ISK203", Assert.Single(Validate(Nested(64)).Diagnostics).Code);
        Assert.Equal("ISK103", Assert.Single(Validate(Nested(65)).Diagnostics).Code);
    }

    [Theory]
    [InlineData("null", "", "ISK203")]
    [InlineData("version: '2.0'", "/version", "ISK204")]
    [InlineData("metadata: {project: ' '}", "/metadata/project", "ISK204")]
    [InlineData("metadata: {}", "/metadata/project", "ISK201")]
    [InlineData("target: {provider: aws}", "/target/provider", "ISK204")]
    [InlineData("resources: []", "/resources", "ISK204")]
    [InlineData("resources: [null]", "/resources/0", "ISK203")]
    [InlineData("resources: [{expected: {}}]", "/resources/0/expected", "ISK204")]
    [InlineData("resources: [{assertions: []}]", "/resources/0/assertions", "ISK204")]
    [InlineData("resources: [{assertions: [{}]}]", "/resources/0/assertions/0/path", "ISK201")]
    [InlineData("resources: [{assertions: [{path: 0}]}]", "/resources/0/assertions/0/path", "ISK203")]
    [InlineData("resources: [{assertions: [{bad: 0}]}]", "/resources/0/assertions/0/bad", "ISK202")]
    [InlineData("resources: [{assertions: [{operator: bad}]}]", "/resources/0/assertions/0/operator", "ISK204")]
    [InlineData("resources: [{design: {requirements: [1]}}]", "/resources/0/design/requirements/0", "ISK203")]
    [InlineData("resources: [{design: {extra: x}}]", "/resources/0/design/extra", "ISK202")]
    [InlineData("metadata: {a/b~: 1}", "/metadata/a~1b~0", "ISK202")]
    public void ReportsConstraintAtExactPath(string yaml, string path, string code)
    {
        var errors = Validate(yaml).Diagnostics;
        var error = Assert.Single(errors, d => d.Path == path);
        Assert.Equal(code, error.Code);
        Assert.True(error.Line >= 1);
        Assert.True(error.Column >= 1);
    }

    [Fact]
    public void DiagnosticsAreOrderedAndIdentifyTheirResource()
    {
        const string yaml = "resources:\n  - id: first\n  - id: second\n    name: false";
        var errors = Validate(yaml).Diagnostics;
        Assert.Equal(errors.OrderBy(d => d.Path, StringComparer.Ordinal), errors);
        Assert.Equal(errors.ToArray(), Validate(yaml).Diagnostics.ToArray());
        var error = Assert.Single(errors, d => d.Path == "/resources/1/name");
        Assert.Equal("second", error.ResourceId);
        Assert.Equal(4, error.Line);
        Assert.Equal(5, error.Column);
        Assert.Equal("string", error.Expected);
        Assert.Equal("boolean", error.Actual);
        Assert.Equal("missing", Assert.Single(errors, d => d.Path == "/resources/0/name").Actual);
    }
}
