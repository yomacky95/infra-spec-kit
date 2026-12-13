using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public class CatalogTests
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name));

    private static readonly string Spec = Sample("widgets.yaml");
    private static readonly string Widgets = Sample("catalogs/widgets.catalog.yaml");
    private static readonly string Storage = Sample("catalogs/storage.catalog.yaml");
    private static readonly string StorageDisplay = Sample("display-catalogs/storage.catalog.yaml");

    private static ValidationResult Validate(string yaml) =>
        SpecificationValidator.Validate(Spec, "spec.yaml", [new("catalog.yaml", yaml)]);

    [Theory]
    [InlineData("1.0", "display: [{path: /a, name: {ja: A}}]", "ISK201", "/properties")]
    [InlineData("1.1", "", "ISK201", "/properties")]
    [InlineData("1.1", "policy: [{path: /a, required: true}]", "ISK201", "/properties")]
    [InlineData("1.1", "display: []", "ISK204", "/display")]
    [InlineData("1.1", "display: null", "ISK203", "/display")]
    [InlineData("1.1", "display: [{path: /a, name: {}}]", "ISK204", "/display/0/name")]
    [InlineData("1.1", "display: [{path: /a, name: {ja: A}}, {path: /a, name: {ja: B}}]", "ISK301", "/display/1/path")]
    [InlineData("1.1", "properties: []\ndisplay: [{path: /a, name: {ja: A}}]", "ISK204", "/properties")]
    public void RejectsInvalidDisplayCatalogs(string version, string sections, string code, string path)
    {
        string header = $"""
            formatVersion: "{version}"
            catalogVersion: v1
            provider: azure
            resourceType: Example.Provider/widgets
            apiVersion: "2099-01-01"
            """;
        var result = Validate(header + "\n" + sections);
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal((code, path), (error.Code, error.Path));
        Assert.Null(result.Catalogs);
    }

    [Fact]
    public void Format11StillAcceptsApiDefinitionsWithoutDisplay()
    {
        var result = Validate("""
            formatVersion: "1.1"
            catalogVersion: v1
            provider: azure
            resourceType: Example.Provider/widgets
            apiVersion: "2099-01-01"
            properties: [{path: /properties/capacity, type: integer}]
            """);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(["/properties/featureEnabled"], Assert.Single(result.Catalogs!).UnregisteredPaths);
    }

    [Fact]
    public void PolicyMaskPreventsValueLabelsFromRevealingTheValueWithoutApiDefinitions()
    {
        string yaml = StorageDisplay.TrimEnd() + "\npolicy: [{path: /location, sensitive: true}]";
        var result = SpecificationValidator.ReadDesign(Sample("storage.yaml"), "spec.yaml",
            out var design, [new("display.yaml", yaml)]);
        Assert.Empty(result.Diagnostics);
        var location = Assert.Single(design!.Resources).Parameters.Single(p => p.Path == "/location");
        Assert.True(location.IsMasked);
        Assert.Equal("[MASKED]", location.Value);
        Assert.Equal("[MASKED]", location.DisplayValue);
    }

    [Fact]
    public void FormatVersionDoesNotDisambiguateCatalogsOrOverrideApiVersion()
    {
        string spec = Sample("storage.yaml");
        var display = new CatalogSource("display.yaml", StorageDisplay);
        var duplicate = SpecificationValidator.Validate(spec, "spec.yaml", [new("api.yaml", Storage), display]);
        Assert.Equal("ISK303", Assert.Single(duplicate.Diagnostics).Code);

        string other = spec.Replace("2025-08-01", "2025-08-02");
        var result = SpecificationValidator.ReadDesign(other, "spec.yaml", out var design, [display]);
        Assert.Equal("apiVersionMismatch", Assert.Single(result.Catalogs!).Status);
        Assert.Equal("/location", Assert.Single(design!.Resources).Parameters[0].Name);
        var strict = SpecificationValidator.Validate(other, "spec.yaml", [display], strict: true);
        Assert.Equal("ISK408", Assert.Single(strict.Diagnostics).Code);
    }

    [Fact]
    public void DisplayCanBeExtendedWithPolicyAndApiConstraintsIndependently()
    {
        string spec = Sample("storage.yaml");
        string yaml = StorageDisplay.TrimEnd() + "\npolicy: [{path: /location, forbiddenValues: [japaneast]}]";
        ValidationResult Check(string catalog) =>
            SpecificationValidator.Validate(spec, "spec.yaml", [new("catalog.yaml", catalog)]);

        var policy = Check(yaml);
        Assert.Equal("ISK405", Assert.Single(policy.Diagnostics).Code);
        Assert.Contains("/location", Assert.Single(policy.Catalogs!).UnregisteredPaths);
        var combined = Check(yaml + "\nproperties: [{path: /location, type: integer}]");
        Assert.Equal(["ISK402", "ISK405"], combined.Diagnostics.Select(d => d.Code));
        Assert.DoesNotContain("/location", Assert.Single(combined.Catalogs!).UnregisteredPaths);
    }

    [Theory]
    [InlineData("[{value: 1, label: a}, {value: 1.0, label: b}]", "ISK307")]
    [InlineData("[{value: [a], label: invalid}]", "ISK307")]
    [InlineData("[{value: 0, label: ''}]", "ISK204")]
    [InlineData("[{value: 0}]", "ISK201")]
    public void RejectsAmbiguousOrIncompleteValueLabels(string pairs, string code)
    {
        var result = Validate(Widgets.Replace("order: 10", $"order: 10\n    valueLabels: {pairs}"));
        var error = Assert.Single(result.Diagnostics);
        Assert.Equal(code, error.Code);
        Assert.StartsWith("/display/0/valueLabels/", error.Path);
    }

    [Fact]
    public void DisplayLabelsRespectJsonTypesAndDoNotChangeTheStoredValue()
    {
        var catalog = Widgets.Replace("order: 10", """
            order: 10
                description: fallback
                valueLabels:
                  - {value: '0', label: string}
                  - {value: false, label: boolean}
                  - {value: 0, label: zero}
            """);
        var result = SpecificationValidator.ReadDesign(Spec, "spec.yaml", out var design,
            [new("catalog.yaml", catalog)]);
        Assert.Empty(result.Diagnostics);
        Assert.NotNull(design);
        var parameter = design.Resources.Single().Parameters[0];
        Assert.Equal("0", parameter.Value);
        Assert.Equal("zero", parameter.DisplayValue);
        Assert.Equal("fallback", parameter.Description);
    }

    [Fact]
    public void ApiDisplayAndPolicyAreIndependent()
    {
        var errors = new List<Diagnostic>();
        var catalog = Catalog.Read(new("widgets.yaml", Widgets), errors);
        Assert.Empty(errors);
        Assert.NotNull(catalog);
        const string path = "/properties/capacity";
        Assert.Equal("integer", catalog.Properties[path].GetProperty("type").GetString());
        Assert.Equal(20, catalog.Properties[path].GetProperty("allowedValues")[2].GetInt32());
        Assert.Equal("容量", catalog.Display[path].GetProperty("name").GetProperty("ja").GetString());
        Assert.Equal("Capacity", catalog.Display[path].GetProperty("name").GetProperty("en").GetString());
        Assert.True(catalog.Policy[path].GetProperty("required").GetBoolean());
        Assert.Equal(20, catalog.Policy[path].GetProperty("forbiddenValues")[0].GetInt32());
    }

    [Theory]
    [InlineData("formatVersion: \"1.0\"", "formatVersion: \"2.0\"", "/formatVersion", "ISK204")]
    [InlineData("catalogVersion: \"2026.12\"", "catalogVersion: 2026.12", "/catalogVersion", "ISK203")]
    [InlineData("provider: azure", "provider: aws", "/provider", "ISK204")]
    [InlineData("apiVersion:", "apiVersion: old\napiVersion:", "/apiVersion", "ISK102")]
    [InlineData("resourceType:", "resourceTypo:", "/resourceTypo", "ISK202")]
    [InlineData("/properties/capacity", "capacity", "/properties/0/path", "ISK204")]
    [InlineData("/properties/capacity", "/bad~2", "/properties/0/path", "ISK204")]
    [InlineData("type: integer", "type: sensitive-value", "/properties/0/type", "ISK204")]
    [InlineData("[0, 10, 20]", "[0, 0]", "/properties/0/allowedValues", "ISK204")]
    [InlineData("[0, 10, 20]", "[0, sensitive-value]", "/properties/0/allowedValues/1", "ISK302")]
    [InlineData("[0, 10, 20]", "[0, false]", "/properties/0/allowedValues/1", "ISK302")]
    [InlineData("ja: 容量", "fr: Capacité", "/display/0/name/fr", "ISK202")]
    [InlineData("required: true", "required: 1", "/policy/0/required", "ISK203")]
    [InlineData("policy:", "  - {path: /properties/capacity, name: {ja: 例}}\npolicy:", "/display/1/path", "ISK301")]
    public void RejectsInvalidDefinitionsAtTheSource(string before, string after, string path, string code)
    {
        var result = Validate(Widgets.Replace(before, after));
        var error = Assert.Single(result.Diagnostics, d => d.Path == path && d.Code == code);
        Assert.Equal("catalog.yaml", error.File);
        Assert.True(error.Line >= 1);
        Assert.True(error.Column >= 1);
        Assert.DoesNotContain("sensitive-value", error.ToString());
        Assert.Null(result.Catalogs);
    }

    [Theory]
    [InlineData("properties: [", "ISK101")]
    [InlineData("properties: &items []", "ISK103")]
    [InlineData("{}", "ISK201")]
    [InlineData("null", "ISK203")]
    public void RejectsMalformedCatalogEvenWhenAnotherFileMatches(string yaml, string code)
    {
        var result = SpecificationValidator.Validate(Spec, "spec.yaml",
            [new("valid.yaml", Widgets), new("bad.yaml", yaml)], "2026.12");
        Assert.Contains(result.Diagnostics, d => d.File == "bad.yaml" && d.Code == code);
        Assert.Null(result.Catalogs);
    }

    [Fact]
    public void DisplayAndPolicyAloneDoNotRegisterAnApiPath()
    {
        string yaml = Widgets.ReplaceLineEndings("\n")
            .Replace("properties:\n  - path: /properties/capacity", "properties:\n  - path: /other");
        var match = Assert.Single(Validate(yaml).Catalogs!);
        Assert.Equal(["/properties/capacity", "/properties/featureEnabled"], match.UnregisteredPaths);
    }

    [Fact]
    public void RequiresExplicitEditionAndNeverChoosesByOrder()
    {
        var first = new CatalogSource("first.yaml", Widgets);
        var other = new CatalogSource("other.yaml", Widgets.Replace("2026.12", "2027.01"));
        foreach (var sources in new[] { new[] { first, other }, new[] { other, first } })
        {
            ValidationResult Run(string? version) =>
                SpecificationValidator.Validate(Spec, "spec.yaml", sources, version);
            Assert.Equal("ISK306", Assert.Single(Run(null).Diagnostics).Code);
            Assert.Equal("ISK305", Assert.Single(Run("absent").Diagnostics).Code);
            Assert.Equal("first.yaml", Assert.Single(Run("2026.12").Catalogs!).File);
            Assert.Equal("other.yaml", Assert.Single(Run("2027.01").Catalogs!).File);
        }
        var unrelated = new CatalogSource("unrelated.yaml", Storage.Replace("2026.12", "2027.01"));
        var missing = SpecificationValidator.Validate(Spec, "spec.yaml", [first, unrelated], "2027.01");
        Assert.Equal("ISK305", Assert.Single(missing.Diagnostics).Code);
    }

    [Fact]
    public void ResolvesMixedTypesWithoutApiFallbackOrValueDisclosure()
    {
        string yaml = Spec.TrimEnd() + "\n" + """
              - id: second
                type: Microsoft.Storage/storageAccounts
                name: example
                apiVersion: "2025-08-01"
                expected: {properties: {allowBlobPublicAccess: false}}
              - id: third
                type: Example.Provider/widgets
                name: different
                apiVersion: "2099-01-02"
                expected: {properties: {capacity: 0}}
              - id: fourth
                type: Unknown/type
                name: unknown
                apiVersion: "2099-01-01"
                expected: {a/b~: [sensitive-value, {}, []]}
            """;
        var result = SpecificationValidator.Validate(yaml, "spec.yaml",
            [new("one.yaml", Widgets), new("two.yaml", Storage)]);
        Assert.Empty(result.Diagnostics);
        var matches = result.Catalogs!;
        Assert.Equal(["matched", "matched", "apiVersionMismatch", "notFound"], matches.Select(m => m.Status));
        Assert.Equal(["/properties/featureEnabled"], matches[0].UnregisteredPaths);
        Assert.Empty(matches[1].UnregisteredPaths);
        Assert.Null(matches[2].File);
        Assert.Null(matches[2].CatalogVersion);
        Assert.Equal(["/properties/capacity"], matches[2].UnregisteredPaths);
        Assert.Equal(["/a~1b~0/0", "/a~1b~0/1", "/a~1b~0/2"], matches[3].UnregisteredPaths);
    }
}
