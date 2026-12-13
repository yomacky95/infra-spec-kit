using System.Text.Json;
using InfraSpecKit.Core;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class ArrayMatchingTests
{
    private const string Items = "[{name: hidden-A, value: 1}, {name: hidden-B, value: null}]";
    private const string Rules = "[{path: /items, key: name}]";
    private const string Actual = """[{"name":"hidden-B","value":null},{"name":"hidden-A","value":1}]""";

    private static string Design(string items = Items, string? rules = Rules) => $$"""
        version: "1.0"
        metadata: {project: Demo, environment: test}
        target: {provider: azure, subscriptionId: example, resourceGroup: demo}
        resources:
          - id: widget
            name: demo
            type: Microsoft.Fiction/widgets
            apiVersion: "2099-01-01"
            expected: {items: {{items}}}
        """ + (rules is null ? "" : $"\n    arrayMatching: {rules}");

    private static ComparisonResult Compare(string actual, string? yaml = null)
    {
        var result = OfflineTest.Run(yaml ?? Design(), "{\"resources\":{\"widget\":{\"items\":" + actual + "}}}");
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(result));
        return result;
    }

    [Fact]
    public void MatchingIsOptInAndUsesDesignOrder()
    {
        var pass = Compare(Actual);
        Assert.Equal(CheckStatus.PASS, pass.Status);
        Assert.Equal(["/items/0/name", "/items/0/value", "/items/1/name", "/items/1/value"],
            pass.Checks.Select(c => c.Path));
        Assert.Equal(pass.Checks, Compare("""[{"name":"hidden-A","value":1,"extra":true},{"name":"hidden-B","value":null}]""").Checks);
        Assert.Equal(CheckStatus.FAIL, Compare(Actual, Design(rules: null)).Status);

        string yaml = Design().Replace("expected: {", "expected: {other: [1, 2], ");
        var ordered = OfflineTest.Run(yaml, "{\"resources\":{\"widget\":{\"other\":[2,1],\"items\":" + Actual + "}}}");
        Assert.Equal(["/other/0", "/other/1"], ordered.Checks.Where(c => c.Status == CheckStatus.FAIL).Select(c => c.Path));
    }

    [Theory]
    [InlineData("null", "/items", "typeMismatch")]
    [InlineData("{}", "/items", "typeMismatch")]
    [InlineData("""[{"name":"hidden-A","value":1}]""", "/items/1", "missingArrayItem")]
    [InlineData("""[{"name":"hidden-B","value":false},{"name":"hidden-A","value":1}]""", "/items/1/value", "typeMismatch")]
    [InlineData("""[{"name":"hidden-B","value":null},{"name":"hidden-A","value":2}]""", "/items/0/value", "valueMismatch")]
    [InlineData("""[{"name":"hidden-B"},{"name":"hidden-A","value":1}]""", "/items/1/value", "missingProperty")]
    [InlineData("""[{"name":"hidden-C"},{"name":"hidden-B","value":null},{"name":"hidden-A","value":1}]""", "/items", "unexpectedArrayItem")]
    public void DifferencesUseOnlyDesignPointers(string observed, string path, string reason)
    {
        var result = Compare(observed);
        Assert.Equal(CheckStatus.FAIL, result.Status);
        var failure = Assert.Single(result.Checks, c => c.Status == CheckStatus.FAIL);
        Assert.Equal((path, reason), (failure.Path, failure.Reason));
    }

    [Fact]
    public void EmptyArraysAndOrdinalKeyReplacementHaveStableCounts()
    {
        Assert.Equal(new CheckSummary(1, 0, 0, 0), Compare("[]", Design("[]")).Summary);
        Assert.Equal(new CheckSummary(0, 1, 0, 0), Compare(Actual, Design("[]")).Summary);
        Assert.Equal(new CheckSummary(0, 2, 0, 0), Compare("[]").Summary);
        var changes = Compare(Actual.Replace("hidden-A", "hidden-a"));
        Assert.Equal(["missingArrayItem", "match", "match", "unexpectedArrayItem"], changes.Checks.Select(c => c.Reason));
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("[1]")]
    [InlineData("[{}]")]
    [InlineData("""[{"name":null}]""")]
    [InlineData("""[{"name":"  "}]""")]
    [InlineData("""[{"name":42}]""")]
    [InlineData("""[{"name":true}]""")]
    [InlineData("""[{"name":{"hidden-field":"hidden-value"}}]""")]
    [InlineData("""[{"name":"hidden-A"},{"name":"hidden-A"}]""", "duplicateArrayKey", "ISK411")]
    public void InvalidKeysAreDesignErrorsOrObservationErrors(string items, string reason = "invalidArrayKey", string code = "ISK410")
    {
        var design = Design(items);
        var validation = SpecificationValidator.Validate(design, "demo.yaml");
        var diagnostic = Assert.Single(validation.Diagnostics);
        Assert.Equal((code, "/resources/0/arrayMatching/0/key"), (diagnostic.Code, diagnostic.Path));
        Assert.NotNull(diagnostic.Line);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(validation));
        Assert.Equal("invalidDesign", Assert.Single(Compare(Actual, design).Checks).Reason);

        var result = Compare(items);
        Assert.Equal(new ConfigurationCheck("widget", "/items", null, CheckStatus.ERROR, reason), Assert.Single(result.Checks));
        foreach (var (name, data) in new (string, object)[] { ("diagnostics", validation), ("test-result", result) })
        {
            var schema = JsonSchema.FromText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name + ".schema.json")));
            Assert.True(schema.Evaluate(JsonSerializer.SerializeToElement(data, JsonSerializerOptions.Web)).IsValid);
        }
    }

    [Theory]
    [InlineData("[]", "ISK204")]
    [InlineData("[{path: /items}]", "ISK201")]
    [InlineData("[{path: /items, key: 0}]", "ISK203")]
    [InlineData("[{path: /items, key: ' '}]", "ISK204")]
    [InlineData("[{path: /items, key: name, other: false}]", "ISK202")]
    [InlineData("[{path: /~2, key: name}]", "ISK204")]
    [InlineData("[{path: items, key: name}]", "ISK204")]
    [InlineData("[{path: /missing, key: name}]", "ISK409")]
    [InlineData("[{path: /items/0, key: name}]", "ISK409")]
    [InlineData("[{path: /items, key: name}, {path: /items, key: value}]", "ISK409")]
    public void BadRulesAreRejectedWithoutACatalog(string rules, string code)
    {
        var result = SpecificationValidator.Validate(Design(rules: rules), "demo.yaml");
        Assert.Contains(result.Diagnostics, d => d.Code == code && d.Path.StartsWith("/resources/0/arrayMatching", StringComparison.Ordinal));
    }

    [Fact]
    public void RulesBelongOnlyToTheirResource()
    {
        string yaml = Design() + """

              - id: ordered
                name: ordered
                type: Microsoft.Fiction/widgets
                apiVersion: "2099-01-01"
                expected: {items: [{name: hidden-A}, {name: hidden-B}]}
            """;
        string snapshot = "{\"resources\":{\"widget\":{\"items\":" + Actual + "},\"ordered\":{\"items\":" + Actual + "}}}";
        var result = OfflineTest.Run(yaml, snapshot);
        Assert.Equal(new CheckSummary(4, 2, 0, 0), result.Summary);
        Assert.All(result.Checks, c => Assert.Equal(c.ResourceId == "widget" ? CheckStatus.PASS : CheckStatus.FAIL, c.Status));
    }

    [Fact]
    public void AmbiguousObservedKeysNeverProducePartialMatches()
    {
        var first = Compare("""[{"name":"hidden-A"},{"name":"hidden-A"},null]""");
        var last = Compare("""[null,{"name":"hidden-A"},{"name":"hidden-A"}]""");
        Assert.Equal(first.Checks, last.Checks);
        Assert.Equal("invalidArrayKey", Assert.Single(first.Checks).Reason);
    }

    [Fact]
    public void NestedRulesUseEscapedDesignPathsEvenUnderProtectedFields()
    {
        var yaml = Design("[{name: a, 'secret/stuff~': [{id: x}, {id: y}]}, {name: b}]",
            "[{path: /items, key: name}, {path: /items/0/secret~1stuff~0, key: id}]");
        var report = Compare("""[{"name":"b"},{"name":"a","secret/stuff~":[{"id":"y"},{"id":"x"}]}]""", yaml);
        Assert.Equal(CheckStatus.PASS, report.Status);
        Assert.Equal(["/items/0/name", "/items/0/secret~1stuff~0", "/items/0/secret~1stuff~0", "/items/1/name"],
            report.Checks.Select(c => c.Path));
    }

    private static IReadOnlyList<DesignDifference> Changes(string before, string after)
    {
        var changes = ReviewPlan.Prepare(after, before)!.Changes!;
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(changes));
        return changes;
    }

    [Fact]
    public void OnlyDeclaredArraysIgnoreMovesInDesignReviews()
    {
        const string reversed = "[{name: hidden-B, value: null}, {name: hidden-A, value: 1.0}]";
        Assert.Empty(Changes(Design(), Design(reversed)));
        Assert.Empty(Changes(Design("[]"), Design("[]")));
        var ordered = Changes(Design(Items, null), Design(reversed, null));
        Assert.Equal(["/items/0/name", "/items/0/value", "/items/1/name", "/items/1/value"], ordered.Select(d => d.Path));
        Assert.All(ordered, d => Assert.Equal("expected", d.Area));
    }

    [Fact]
    public void AdditionsAndChangesUseNewPositionsAndRemovalsUseOldPositions()
    {
        string after = Design("[{name: hidden-B, value: false}, {name: hidden-C, value: 1}]");
        Assert.Equal([
            new DesignDifference("widget", "expected", "/items/0/value", "typeChanged"),
            new DesignDifference("widget", "expected", "/items/1", "added"),
            new DesignDifference("widget", "expected", "/items/0", "removed")
        ], Changes(Design(), after));
        Assert.Equal(["added", "added"], Changes(Design("[]"), Design()).Select(d => d.Kind));
        Assert.Equal(["removed", "removed"], Changes(Design(), Design("[]")).Select(d => d.Kind));
        Assert.Equal(["added", "removed"], Changes(Design(), Design(Items.Replace("hidden-A", "hidden-a"))).Select(d => d.Kind));
    }

    [Theory]
    [InlineData(null, "name", "added")]
    [InlineData("name", null, "removed")]
    [InlineData("name", "code", "changed")]
    public void RuleChangesAreDistinctEvenForIdenticalValues(string? oldKey, string? newKey, string kind)
    {
        string With(string? key, bool reverse = false)
        {
            const string a = "{name: hidden-A, code: one}", b = "{name: hidden-B, code: two}";
            return Design(reverse ? $"[{b}, {a}]" : $"[{a}, {b}]", key is null ? null : Rules.Replace("name", key));
        }
        var rule = new DesignDifference("widget", "arrayMatching", "/items", kind);
        Assert.Equal(rule, Assert.Single(Changes(With(oldKey), With(newKey))));
        var changed = Changes(With(oldKey), With(newKey, true));
        Assert.Equal(rule, changed[0]);
        Assert.Equal(4, changed.Count(c => c.Area == "expected" && c.Kind == "changed"));
    }

    [Fact]
    public void NestedRulesFollowMatchedParentsAndIgnoreDeclarationOrder()
    {
        const string before = "[{name: hidden-A, 'a/b~': [{id: hidden-X, n: 1}, {id: hidden-Y}]}, {name: hidden-B}]";
        const string after = "[{name: hidden-B}, {name: hidden-A, 'a/b~': [{id: hidden-Y}, {id: hidden-X, n: 1}]}]";
        string old = Design(before, "[{path: /items, key: name}, {path: /items/0/a~1b~0, key: id}]");
        string next = Design(after, "[{path: /items/1/a~1b~0, key: id}, {path: /items, key: name}]");
        Assert.Empty(Changes(old, next));
        Assert.Equal(new DesignDifference("widget", "expected", "/items/1/a~1b~0/1/n", "changed"),
            Assert.Single(Changes(old, next.Replace("n: 1", "n: 2"))));
        var removed = Changes(old, next.Replace(", n: 1", ""));
        Assert.Equal(new DesignDifference("widget", "expected", "/items/0/a~1b~0/0/n", "removed"), Assert.Single(removed));
        Assert.Equal(new DesignDifference("widget", "arrayMatching", "/items/0/a~1b~0", "removed"),
            Assert.Single(Changes(old, Design(before))));
    }

    [Fact]
    public void RuleOrderAloneDoesNotChangeUnmovedArrays()
    {
        const string rules = "[{path: /items, key: name}, {path: /items/0/children, key: id}]";
        string old = Design("[{name: hidden-A, children: []}]", rules);
        Assert.Empty(Changes(old, old.Replace(rules, "[{path: /items/0/children, key: id}, {path: /items, key: name}]")));
        Assert.Equal("changed", Assert.Single(Changes(old, old.Replace("key: id", "key: title"))).Kind);
    }

    [Fact]
    public void ProtectedArraysRespectOrderRulesButCollapseAllChildChanges()
    {
        const string rules = "[{path: /items/0/value/hidden-child, key: id}]";
        const string a = "{id: hidden-A, n: 1}", b = "{id: hidden-B, n: 2}";
        string With(string items) => Design($"[{{name: apiKey, value: {{hidden-child: [{items}]}}}}]", rules);
        string old = With($"{a}, {b}");
        Assert.Empty(Changes(old, With($"{b}, {a}")));
        Assert.Equal(new DesignDifference("widget", "expected", "/items/0/value", "changed"),
            Assert.Single(Changes(old, With($"{b}, {a}").Replace("n: 2", "n: 4").Replace("n: 1", "n: 3"))));
        Assert.Equal(new DesignDifference("widget", "arrayMatching", "/items/0/value", "changed"),
            Assert.Single(Changes(old, old.Replace("key: id", "key: id2").Replace("{id:", "{id2:")),
                change => change.Area == "arrayMatching"));
    }
}
