using System.Text.Json;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class CatalogEditPlanTests
{
    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", name)).ReplaceLineEndings("\n");

    private static CatalogSource Labels => new("labels.yaml", Sample("display-catalogs/starter.catalog.yaml"));

    [Fact]
    public void AddsOnlyMissingEntriesAndDoesNotChangeStrictValidation()
    {
        string yaml = Sample("widgets.yaml").Replace("featureEnabled: false", "featureEnabled: false\n        retryCount: 3");
        var source = new CatalogSource("widgets.yaml", Sample("catalogs/widgets.catalog.yaml"));
        var plan = CatalogEditPlan.Create(yaml, [source]);
        Assert.Equal("incomplete", plan.Status);
        var group = Assert.Single(plan.Groups);
        Assert.Equal(3, group.Coverage.TotalPaths);
        Assert.Equal([new DisplayEdit("/properties/featureEnabled", DisplayEditKind.Add),
            new DisplayEdit("/properties/retryCount", DisplayEditKind.Add)], group.Edits);
        Assert.Equal(group.Coverage.MissingPaths, group.Edits.Select(e => e.Path));

        var edited = source with
        {
            Yaml = source.Yaml.Replace("policy:", """
                  - {path: /properties/featureEnabled, name: {ja: 機能の有効化}}
                  - {path: /properties/retryCount, name: {ja: 再試行回数}}
                policy:
                """)
        };
        var complete = CatalogEditPlan.Create(yaml, [edited]);
        Assert.Equal("complete", complete.Status);
        Assert.Empty(Assert.Single(complete.Groups).Edits);
        foreach (var catalog in new[] { source, edited })
        {
            var strict = SpecificationValidator.Validate(yaml, "design.yaml", [catalog], strict: true);
            Assert.Equal(["ISK406", "ISK406"], strict.Diagnostics.Select(d => d.Code));
        }
    }

    [Fact]
    public void UpdatesEnglishOnlyAndPlaceholderNamesInTheSelectedVersion()
    {
        string yaml = Sample("starter.yaml");
        var draft = new CatalogSource("draft.yaml", Labels.Yaml.Replace("2026.12", "draft")
            .Replace("ja: 同時に受け付ける注文数", "en: Capacity")
            .Replace("ja: 外部からのアクセス", "ja: /properties/publicAccess"));
        var group = Assert.Single(CatalogEditPlan.Create(yaml, [Labels, draft], "draft").Groups);
        Assert.Equal("draft", group.Coverage.CatalogVersion);
        Assert.Equal([new DisplayEdit("/properties/capacity", DisplayEditKind.Update),
            new DisplayEdit("/properties/publicAccess", DisplayEditKind.Update)], group.Edits);
        Assert.Equal("complete", CatalogEditPlan.Create(yaml, [draft, Labels], "2026.12").Status);
        var ambiguous = CatalogEditPlan.Create(yaml, [Labels, draft]);
        Assert.Equal(["ISK306"], ambiguous.ErrorCodes);
        Assert.Empty(ambiguous.Groups);
    }

    [Fact]
    public void DoesNotSuggestEditsForUnknownTypesOrOtherApiVersions()
    {
        var storage = new CatalogSource("storage.yaml", Sample("catalogs/storage.catalog.yaml"));
        var wrongApi = storage with { Yaml = storage.Yaml.Replace("2025-08-01", "2025-08-02") };
        var plan = CatalogEditPlan.Create(Sample("targets.yaml"), [wrongApi]);
        Assert.Equal("incomplete", plan.Status);
        Assert.Equal(["notFound", "apiVersionMismatch"], plan.Groups.Select(g => g.Coverage.Status));
        Assert.All(plan.Groups, g =>
        {
            Assert.Empty(g.Edits);
            Assert.Null(g.Coverage.CatalogVersion);
            Assert.Equal(g.Coverage.TotalPaths, g.Coverage.MissingPaths.Count);
        });
        var complete = CatalogEditPlan.Create(Sample("storage.yaml"), [storage]);
        Assert.Equal("complete", complete.Status);
        Assert.Equal(7, Assert.Single(complete.Groups).Coverage.TotalPaths);
    }

    [Fact]
    public void DeduplicatesAcrossTargetsAndReviewsProtectedOccurrencesRegardlessOfOrder()
    {
        string yaml = Sample("targets.yaml").Replace("location: japaneast\n      sku:", "location: 'token=hidden-value'\n      sku:");
        string[] resources = yaml.Split("\n  - id: storage-");
        string reversed = resources[0] + "\n  - id: storage-" + resources[2] + "\n  - id: storage-" + resources[1];
        var catalog = new CatalogSource("storage.yaml", Sample("display-catalogs/storage.catalog.yaml")
            .Replace("ja: 配置リージョン", "en: Region"));
        var plan = CatalogEditPlan.Create(yaml, [catalog]);
        var storage = plan.Groups[1];
        Assert.Equal(6, storage.Coverage.TotalPaths);
        Assert.Equal(6, storage.Edits.Count);
        Assert.Equal(new DisplayEdit("/location", DisplayEditKind.Review), storage.Edits[0]);
        Assert.Equal(storage.Coverage.MissingPaths, storage.Edits.Select(e => e.Path));
        Assert.Equal(JsonSerializer.Serialize(plan), JsonSerializer.Serialize(CatalogEditPlan.Create(reversed, [catalog])));
    }

    [Fact]
    public void UsesOnlyProtectedReportPointersAndNeverCopiesValuesOrLabels()
    {
        string yaml = Sample("keyed-arrays.yaml").Replace("east", "hidden-east").TrimEnd() + "\n" + """
                    'a/b~': [null, false]
                    password: {hidden-child: true}
                    internal: {hidden-custom: hidden-value}
                    pairs: [{name: apiKey, value: {hidden-nested: true}}]
            """;
        var catalog = new CatalogSource("labels.yaml", Labels.Yaml.TrimEnd() + "\n" + """
              - path: /properties/routes/0/capacity
                name: {ja: hidden-label}
              - path: /properties/routes/1/capacity
                name: {ja: 'token=hidden-label'}
            policy:
              - {path: /properties/internal, sensitive: true}
            """);
        var plan = CatalogEditPlan.Create(yaml, [catalog]);
        var group = Assert.Single(plan.Groups);
        Assert.Equal(group.Coverage.MissingPaths, group.Edits.Select(e => e.Path));
        Assert.Contains(new DisplayEdit("/properties/a~1b~0/1", DisplayEditKind.Add), group.Edits);
        Assert.DoesNotContain(group.Edits, e => e.Path == "/properties/routes/0/capacity");
        foreach (var path in new[] { "routes/0/name", "routes/1/capacity", "password", "internal", "pairs/0/value" })
            Assert.Contains(new DisplayEdit("/properties/" + path, DisplayEditKind.Review), group.Edits);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(plan));
    }

    [Theory]
    [InlineData("display: [", "ISK101")]
    [InlineData("catalogVersion: 2026.12", "ISK201")]
    public void InvalidCatalogNeverReturnsEditsFromAnotherGroup(string invalid, string code)
    {
        var storage = new CatalogSource("storage.yaml", Sample("display-catalogs/storage.catalog.yaml"));
        var plan = CatalogEditPlan.Create(Sample("targets.yaml"), [storage, new("hidden-file.yaml", invalid)]);
        Assert.Equal("error", plan.Status);
        Assert.Empty(plan.Groups);
        Assert.Contains(code, plan.ErrorCodes);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(plan));
    }

    [Theory]
    [InlineData("type: token=hidden-type", "protectedIdentifier")]
    [InlineData("type: Example.Provider/widgets\n    apiVersion: invalid", "ISK102")]
    public void InvalidInputDiscardsAllGroups(string replacement, string code)
    {
        var yaml = Sample("targets.yaml").Replace("type: Example.Provider/widgets", replacement);
        var plan = CatalogEditPlan.Create(yaml, [Labels]);
        Assert.Equal("error", plan.Status);
        Assert.Empty(plan.Groups);
        Assert.Contains(code, plan.ErrorCodes);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(plan));
    }

    [Fact]
    public void RejectsProtectedIdentifiersEvenInEscapedPointers()
    {
        var yaml = Sample("starter.yaml").TrimEnd() + "\n        'https://user:hidden-password@example.org/': false";
        var plan = CatalogEditPlan.Create(yaml, [Labels]);
        Assert.Equal(["protectedIdentifier"], plan.ErrorCodes);
        Assert.Empty(plan.Groups);
    }
}
