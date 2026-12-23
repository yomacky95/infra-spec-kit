using System.Xml.Linq;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ResultComparisonTests
{
    private static string WidgetsCatalog => Read("catalogs/widgets.catalog.yaml");

    [Fact]
    public void ExactResourceAndPointerChooseNamesIndependentlyOfVerdicts()
    {
        var yaml = Read("widgets.yaml").TrimEnd() + "\n" + """
              - id: other
                name: other-one
                type: Example.Provider/tools
                apiVersion: "2099-01-01"
                expected: {properties: {capacity: 20}}
            """;
        var widgets = Read("reviewed-catalogs/widgets.catalog.yaml").Replace("機能の有効化", "容量");
        var tools = WidgetsCatalog.Replace("/widgets", "/tools").Replace("容量", "工具数");
        var run = RunSnapshot(yaml, """
            {"resources":{"widget":{"properties":{"capacity":0,"featureEnabled":false}},
                          "other":{"properties":{"capacity":20}}}}
            """);
        var labels = ComparisonLabels.Prepare(yaml, [new("widgets", widgets), new("tools", tools)], null);
        var changes = ResultComparison.Compare(run, run).Changes;
        Assert.Equal(3, changes.Count);
        Assert.All(changes, c =>
        {
            Assert.Equal("unchangedPass", c.Kind);
            Assert.Equal(c.Path, labels.Resolve(c).Path);
            Assert.Equal(c.ResourceId == "widget" ? "容量" : "工具数", labels.Resolve(c).Name);
        });
        Assert.Throws<InvalidDataException>(() => ComparisonLabels.Prepare(
            yaml.Replace("id: widget", "id: 'token=one'").Replace("id: other", "id: 'token=two'"),
            [new("widgets", widgets)], null));
    }

    [Theory]
    [InlineData("provider: azure", "provider: example")]
    [InlineData("2099-01-01", "2099-01-02")]
    [InlineData("ja: 容量", "ja: /properties/capacity")]
    [InlineData("ja: 容量", "ja: 'token=hidden-value'")]
    [InlineData("required: true", "sensitive: true")]
    public void UnmatchedPlaceholderOrProtectedNamesAreOmitted(string find, string replace)
    {
        var yaml = Read("widgets.yaml");
        var labels = ComparisonLabels.Prepare(yaml, [new("widgets", WidgetsCatalog.Replace(find, replace))], null);
        var run = RunSnapshot(yaml, Read("offline/widgets.json"));
        Assert.All(ResultComparison.Compare(run, run).Changes, c => Assert.Null(labels.Resolve(c).Name));
    }

    [Fact]
    public void CatalogProtectsChildrenEvenWhenTheLabelIsAbsent()
    {
        var yaml = Read("widgets.yaml");
        var catalog = WidgetsCatalog.ReplaceLineEndings("\n").Replace("properties:\n", "properties:\n  - path: /properties\n    type: object\n    sensitive: true\n");
        File.WriteAllText(Local("sensitive.yaml"), catalog);
        File.WriteAllText(Local("run.json"), Record(yaml, Read("offline/widgets.json")));
        Run(0, "compare-results", Local("run.json"), Local("run.json"), "--design", Sample("widgets.yaml"),
            "--catalog", Local("sensitive.yaml"), "--report", Local("report.html"));
        var html = File.ReadAllText(Local("report.html"));
        Assert.Contains("<code>/properties</code>", html);
        Assert.DoesNotContain("featureEnabled", html);
        Assert.DoesNotContain("capacity", html);
        Assert.DoesNotContain("容量", html);
    }

    [Fact]
    public void NeitherArrayPositionsNorRemovedFieldsReceiveNames()
    {
        var yaml = Read("keyed-arrays.yaml");
        var catalog = WidgetsCatalog.Replace("provider: azure", "provider: example")
            .Replace("/properties/capacity", "/properties/routes/0/capacity");
        var labels = ComparisonLabels.Prepare(yaml, [new("array", catalog)], null);
        var run = RunSnapshot(yaml, Read("offline/keyed-arrays.json"));
        var changes = ResultComparison.Compare(run, run).Changes;
        Assert.Contains(changes, c => c.Path == "/properties/routes/0/capacity");
        Assert.All(changes, c => Assert.Null(labels.Resolve(c).Name));

        var old = Read("widgets.yaml");
        var current = old.Replace("capacity: 0", "size: 0");
        var snapshot = Read("offline/widgets.json");
        File.WriteAllText(Local("old.json"), Record(old, snapshot));
        File.WriteAllText(Local("new.json"), Record(current, snapshot));
        File.WriteAllText(Local("new.yaml"), current);
        Run(1, "compare-results", Local("old.json"), Local("new.json"), "--previous-design", Sample("widgets.yaml"),
            "--design", Local("new.yaml"), "--catalog", Sample("catalogs"), "--report", Local("report.html"));
        var html = File.ReadAllText(Local("report.html"));
        Assert.Contains("/properties/capacity", html);
        Assert.Contains("今回の記録なし", html);
        Assert.DoesNotContain("容量", html);
    }

    [Fact]
    public void VersionSelectionEscapesLabelsAndKeepsEvidenceAndUnlabeledPath()
    {
        var yaml = Read("widgets.yaml");
        var evidence = Record(yaml, Read("offline/widgets.json"));
        File.WriteAllText(Local("run.json"), evidence);
        File.WriteAllText(Local("old.yaml"), WidgetsCatalog);
        File.WriteAllText(Local("new.yaml"), WidgetsCatalog.Replace("2026.12", "new").Replace("容量", "'<script>&容量'"));
        string[] args = ["compare-results", Local("run.json"), Local("run.json"), "--design", Sample("widgets.yaml"), "--format", "json"];
        var plain = Run(0, args);
        var report = Local("report.html");
        Assert.Equal(plain, Run(0, [.. args, "--report", report, "--catalog", directory, "--catalog-version", "new"]));
        Assert.Equal(evidence, File.ReadAllText(Local("run.json")));
        var html = XDocument.Load(report);
        Assert.Empty(html.Descendants("script"));
        var rows = html.Descendants("tr").Select(tr => tr.Value);
        Assert.Contains(rows, row => row.Contains("<script>&容量") && row.Contains("/properties/capacity"));
        Assert.Contains(rows, row => !row.Contains("容量") && row.Contains("/properties/featureEnabled"));
    }

    [Fact]
    public void InvalidOptionsAndCatalogsNeverWriteResults()
    {
        File.WriteAllText(Local("run.json"), Record(Read("widgets.yaml"), Read("offline/widgets.json")));
        string[] args = ["compare-results", Local("run.json"), Local("run.json"), "--design", Sample("widgets.yaml")];
        Assert.Empty(Run(2, [.. args, "--catalog", directory]));
        var report = Local("report.html");
        string[] output = [.. args, "--report", report];
        Assert.Empty(Run(2, [.. output, "--catalog-version", "hidden-version"]));
        var file = Local("hidden-file.yaml");
        File.WriteAllText(Local("first.yaml"), WidgetsCatalog);
        foreach (var invalid in new[] { "hidden-input: [", WidgetsCatalog, WidgetsCatalog.Replace("2026.12", "other") })
        {
            File.WriteAllText(file, invalid);
            Assert.Empty(Run(2, [.. output, "--catalog", directory]));
            Assert.False(File.Exists(report));
        }
        Assert.Empty(Run(2, [.. output, "--catalog", directory, "--catalog-version", "hidden-version"]));
        Assert.False(File.Exists(report));
        File.WriteAllText(report, "existing");
        Assert.Empty(Run(2, [.. output, "--catalog", Sample("catalogs")]));
        Assert.Equal("existing", File.ReadAllText(report));
    }
}
