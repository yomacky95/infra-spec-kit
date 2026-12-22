using System.Text.Json;
using System.Xml.Linq;
using InfraSpecKit.Cli;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class HtmlRenderTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    private string PathTo(string file) => Path.Combine(directory, file);
    public void Dispose() => Directory.Delete(directory, true);

    private string Render(string format, string file, string destination, int exit, params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int result = Program.Run(["render", file, "--format", format, "--output", PathTo(destination), "--json", .. options],
            output, error);
        Assert.Empty(error.ToString());
        Assert.Equal(exit, result);
        string json = output.ToString();
        Assert.Equal(exit == 0, JsonSerializer.Deserialize<JsonElement>(json).GetProperty("valid").GetBoolean());
        Assert.DoesNotContain("hidden-", json);
        return json;
    }

    private static XElement Section(XDocument doc, string id) =>
        Assert.Single(doc.Descendants("section"), s => (string?)s.Attribute("id") == id);

    [Theory]
    [InlineData("starter.yaml", "html", "外部からのアクセス", "許可しない")]
    [InlineData("starter.yaml", "test-spec", "外部からのアクセス", "false")]
    [InlineData("storage.yaml", "html", "配置リージョン", "東日本")]
    [InlineData("storage.yaml", "test-spec", "配置リージョン", "japaneast")]
    public void DisplayOnlyCatalogLabelsRowsAndPreservesTestValues(string file, string format,
        string name, string primary)
    {
        string yaml = File.ReadAllText(Sample(file)).Replace("expected:", "expected:\n      password: hidden-value");
        File.WriteAllText(PathTo(file), yaml);
        Render(format, PathTo(file), "report.html", 0, "--catalog", Sample("display-catalogs"));
        string html = File.ReadAllText(PathTo("report.html"));
        Assert.DoesNotContain("hidden-value", html);
        var section = Section(XDocument.Parse(html), "r01");
        Assert.Contains("[MASKED]", section.Value);
        var row = Assert.Single(section.Descendants("tr"), r => r.Value.Contains(name));
        Assert.Equal(primary, row.Descendants("strong").Single().Value);
    }

    [Theory]
    [InlineData("html", false)]
    [InlineData("html", true)]
    [InlineData("test-spec", false)]
    [InlineData("test-spec", true)]
    public void RenderingIsDeterministicAndRetainsUntranslatedPaths(string format, bool catalog)
    {
        string[] options = catalog ? ["--catalog", Sample("catalogs")] : [];
        string json = Render(format, Sample("widgets.yaml"), "a.html", 0, options);
        Render(format, Sample("widgets.yaml"), "b.html", 0, options);
        Assert.Equal(File.ReadAllBytes(PathTo("a.html")), File.ReadAllBytes(PathTo("b.html")));
        string html = File.ReadAllText(PathTo("a.html"));
        Assert.DoesNotContain("\r", html);
        var doc = XDocument.Parse(html);
        Assert.DoesNotContain(".comparison", Assert.Single(doc.Descendants("style")).Value);
        Assert.Equal(catalog, json.Contains("/properties/featureEnabled"));
        Assert.Equal(catalog, doc.Root!.Value.Contains("容量"));
        var rows = Section(doc, "r01").Descendants("tbody").Single().Elements("tr").ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Contains("/properties/capacity", rows[0].Value);
        Assert.Contains("/properties/featureEnabled", rows[1].Value);
        Assert.Equal(["0", "false"], rows.Select(r => r.Descendants("strong").Single().Value));
        Assert.Equal(format == "test-spec", doc.Root.Value.Contains("未実行"));
    }

    [Theory]
    [InlineData("html", "東日本")]
    [InlineData("test-spec", "japaneast")]
    public void ResourceRequirementsAndAssertionsStayWithTheirOwner(string format, string primary)
    {
        Render(format, Sample("targets.yaml"), "doc.html", 0, "--catalog", Sample("catalogs"));
        var doc = XDocument.Load(PathTo("doc.html"));
        var first = Section(doc, "r01");
        var second = Section(doc, "r02");
        Assert.Equal(primary, first.Descendants("strong").First().Value);
        Assert.Contains("障害時", first.Value);
        Assert.Contains("AVL-001, SEC-001", first.Value);
        Assert.Contains("SEC-001, AUD-001", second.Value);
        Assert.DoesNotContain("AVL-001", second.Value);
        Assert.Contains("$.tags.Owner", first.Value);
        Assert.Contains("TAG-001", first.Value);
        Assert.Contains("exists", first.Value);
        Assert.DoesNotContain("$.tags.Owner", second.Value);
        Assert.Contains("/location", first.Value);
        Assert.Contains("/location", second.Value);
        Assert.Contains("rg-monitoring", Section(doc, "targets").Value);
        Assert.DoesNotContain("SUBSCRIPTION_ID", doc.ToString());
        var links = Section(doc, "requirements").Descendants("dt").Single(d => d.Value == "SEC-001")
            .ElementsAfterSelf("dd").First().Elements("a");
        Assert.Equal(["#r01", "#r02"], links.Select(a => a.Attribute("href")!.Value));
        var ids = doc.Descendants().Attributes("id").Select(a => "#" + a.Value).ToArray();
        Assert.Distinct(ids);
        Assert.All(doc.Descendants("a"), a => Assert.Contains(a.Attribute("href")!.Value, ids));
    }

    [Theory]
    [InlineData("html")]
    [InlineData("test-spec")]
    public void StorageAndHistorySupportCatalogAndExplicitScopeDisclosure(string format)
    {
        Render(format, Sample("storage.yaml"), "legacy.html", 0);
        var legacy = Section(XDocument.Load(PathTo("legacy.html")), "r01");
        Assert.Contains("/properties/publicNetworkAccess", legacy.Value);
        Assert.Contains("ST-001", legacy.Value);
        Assert.DoesNotContain("AZURE_SUBSCRIPTION_ID", legacy.Value);
        Render(format, Sample("change-history.yaml"), "history.html", 0,
            "--catalog", Sample("catalogs"), "--include-scope-ids");
        var doc = XDocument.Load(PathTo("history.html"));
        Assert.Contains("AZURE_SHARED_SUBSCRIPTION_ID", Section(doc, "targets").Value);
        Assert.Contains("公開ネットワークからの接続", Section(doc, "r01").Value);
        var articles = Section(doc, "history").Elements("article").ToList();
        Assert.Equal(4, articles.Count);
        Assert.Contains("2026-12-13", articles[0].Value);
        Assert.Contains("\n\n通信は HTTPS", articles[0].Value);
        Assert.Contains("2026-11-05", articles[^1].Value);
    }

    [Theory]
    [InlineData("html", false)]
    [InlineData("html", true)]
    [InlineData("test-spec", false)]
    [InlineData("test-spec", true)]
    public void UntrustedTextIsInertAndMaskedValuesNeverReachSource(string format, bool catalog)
    {
        string input = PathTo("attack.yaml");
        File.WriteAllText(input, """
            version: "1.0"
            metadata: {project: '</title><script>attack()</script>', environment: 'A & B'}
            target: {provider: azure, subscriptionId: hidden-sub, resourceGroup: rg}
            changeHistory: [{date: "2026-01-01", summary: '<iframe>', details: 'Bearer hidden-history'}]
            resources:
              - id: '" onclick="attack()'
                name: '<img src=x>'
                type: Custom/objects
                apiVersion: v1
                design: {purpose: '<svg>', requirements: ['R,1', 'R&2']}
                expected:
                  'a/b~': [null, "", {}, [], '<script>']
                  password: {nested: hidden-password}
                  list: [{name: apiKey, value: hidden-key}]
                  auth: Bearer hidden-value
                  custom: local-only
                assertions:
                  - {id: '<link>', path: '$.x</code><script>', operator: exists, description: 'token=hidden-description'}
            """);
        string definition = PathTo("catalog.yaml");
        File.WriteAllText(definition, """
            formatVersion: "1.0"
            provider: azure
            resourceType: Custom/objects
            apiVersion: v1
            catalogVersion: v1
            properties: [{path: /custom, type: string, sensitive: true}]
            display:
              - path: /custom
                name: {ja: '</style><script>'}
                valueLabels: [{value: local-only, label: hidden-label}]
            """);
        Render(format, input, "safe.html", 0, catalog ? ["--catalog", definition] : []);
        string html = File.ReadAllText(PathTo("safe.html"));
        Assert.DoesNotContain("hidden-", html);
        Assert.Equal(!catalog, html.Contains("local-only"));
        Assert.Contains("[MASKED]", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("default-src 'none'", html);
        Assert.Contains("/a~1b~0/0", html);
        var doc = XDocument.Parse(html);
        Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName is "script" or "img" or "iframe" or "svg" or "link");
        Assert.Empty(doc.Descendants().Attributes("onclick"));
        Assert.Equal(["R,1", "R&2"], Section(doc, "requirements").Descendants("dt").Select(e => e.Value));
        var values = Section(doc, "r01").Descendants("strong").Select(e => e.Value);
        Assert.Equal(["null", "\"\"", "{}", "[]", "<script>"], values.Take(5));
        if (format == "test-spec")
            Assert.Contains("機密値のため別途確認", html);
    }

    [Theory]
    [InlineData("html")]
    [InlineData("test-spec")]
    public void FailedRenderingDoesNotOverwriteOrLeavePartialFiles(string format)
    {
        string file = Sample("storage.yaml");
        Render(format, file, "invalid.html", 1, "--catalog", Sample("catalogs"), "--strict");
        Render(format, file, "invalid.html", 1, "--catalog", Sample("invalid-catalog.yaml"));
        Assert.Contains("ISK003", Render(format, file, "not-html.xlsx", 2));
        File.WriteAllText(PathTo("existing.html"), "original");
        Assert.Contains("ISK003", Render(format, file, "existing.html", 2));
        Assert.Equal("original", File.ReadAllText(PathTo("existing.html")));
        Assert.Single(Directory.GetFiles(directory));
    }
}
