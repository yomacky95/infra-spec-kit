using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;
using InfraSpecKit.Cli;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class ReviewTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    private string Local(string file) => Path.Combine(directory, file);
    public void Dispose() => Directory.Delete(directory, true);

    private static string Run(int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(expected, Program.Run(args, output, error));
        Assert.DoesNotContain("hidden-", error.ToString() + output);
        return output.ToString();
    }

    private JsonElement Evidence(string name)
    {
        var schema = TestSchemas.Load("evidence");
        string content = File.ReadAllText(Local(name));
        Assert.DoesNotContain("hidden-", content);
        var document = JsonSerializer.Deserialize<JsonElement>(content);
        Assert.True(schema.Evaluate(document).IsValid);
        return document;
    }

    private XDocument Report(string name)
    {
        string html = File.ReadAllText(Local(name));
        Assert.DoesNotContain("hidden-", html);
        var doc = XDocument.Parse(html);
        var ids = doc.Descendants().Attributes("id").Select(a => "#" + a.Value).ToArray();
        Assert.Distinct(ids);
        Assert.All(doc.Descendants("a"), a => Assert.Contains(a.Attribute("href")!.Value, ids));
        Assert.Empty(doc.Descendants("script"));
        return doc;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProtectionCoversTheWholeReviewWorkflow(bool withCatalog)
    {
        const string yaml = """
            version: "1.0"
            metadata: {project: example, environment: test}
            target: {provider: azure, subscriptionId: sample, resourceGroup: example}
            resources:
              - id: demo
                name: widget
                type: Example.Provider/widgets
                apiVersion: "2099-01-01"
                expected:
                  capacity: 10
                  client_secret: {hidden-child: hidden-new}
                  pairs: [{name: apiKey, value: {hidden-field: hidden-pair}}]
                  endpoint: 'https://example.invalid/?sig=hidden-link'
                assertions: [{id: present, path: '$.client_secret.hidden', operator: exists}]
            """;
        string file = Local("design.yaml");
        File.WriteAllText(file, yaml);
        File.WriteAllText(Local("old.yaml"), yaml.Replace("hidden-new", "hidden-old").Replace("capacity: 10", "capacity: 9"));
        File.WriteAllText(Local("snapshot.json"), """
            {"resources":{"demo":{"capacity":9,"client_secret":{"hidden-child":"hidden-observed"},
              "pairs":[{"name":"apiKey","value":{"hidden-field":"hidden-pair"}}],
              "endpoint":"https://example.invalid/?sig=hidden-link"}}}
            """);
        File.WriteAllText(Local("invalid.yaml"), yaml.Replace("hidden-new", "hidden-new, hidden-child: hidden-duplicate"));
        File.WriteAllText(Local("display.yaml"), """
            formatVersion: "1.1"
            catalogVersion: demo
            provider: azure
            resourceType: Example.Provider/widgets
            apiVersion: "2099-01-01"
            display:
              - {path: /capacity, name: {ja: 設計容量}}
              - {path: /client_secret, name: {ja: 認証情報}}
            """);
        string[] catalog = withCatalog ? ["--catalog", Local("display.yaml")] : [];
        foreach (string format in new[] { "json", "text" })
        {
            Assert.Contains("ISK102", Run(1, ["validate", Local("invalid.yaml"), "--format", format, .. catalog]));
            Run(0, "preflight", file, "--snapshot", Local("snapshot.json"), "--format", format);
        }

        foreach (string format in new[] { "html", "test-spec", "xlsx" })
        {
            string report = Local(format == "xlsx" ? "design.xlsx" : format + ".html");
            Run(0, ["render", file, "--format", format, "--output", report, .. catalog]);
            if (format == "xlsx")
            {
                using var archive = ZipFile.OpenRead(report);
                foreach (var entry in archive.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.Ordinal)))
                {
                    using var reader = new StreamReader(entry.Open());
                    Assert.DoesNotContain("hidden-", reader.ReadToEnd());
                }
                using var workbook = new XLWorkbook(report);
                var cells = workbook.Worksheets.SelectMany(s => s.CellsUsed()).Select(c => c.GetString()).ToArray();
                Assert.Contains(cells, value => value.Contains("[MASKED]"));
                Assert.Equal(withCatalog, cells.Contains("設計容量"));
            }
            else
            {
                string html = File.ReadAllText(report);
                Assert.DoesNotContain("hidden-", html);
                Assert.Contains("[MASKED]", html);
                Assert.Equal(withCatalog, html.Contains("設計容量", StringComparison.Ordinal));
            }
        }
        Run(0, "diff", Local("old.yaml"), file, "--report", Local("diff.html"), "--evidence", Local("diff.json"));
        Run(1, ["test", file, "--baseline", Local("old.yaml"), "--snapshot", Local("snapshot.json"),
            "--report", Local("review.html"), "--evidence", Local("review.json"), "--format", "json", .. catalog]);
        foreach (string name in new[] { "diff", "review" })
        {
            var changes = Evidence(name + ".json").GetProperty("design").GetProperty("changes");
            Assert.Equal(["/capacity", "/client_secret"], changes.EnumerateArray().Select(c => c.GetProperty("path").GetString()));
            string report = Report(name + ".html").Root!.Value;
            Assert.Contains("/client_secret", report);
            Assert.Equal(withCatalog && name == "review", report.Contains("設計容量", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void MatchingKeysStayOutOfDesignFilesReportsAndEvidence()
    {
        string design = Local("design.yaml");
        string snapshot = Local("snapshot.json");
        File.WriteAllText(design, File.ReadAllText(Sample("keyed-arrays.yaml"))
            .Replace("east", "hidden-first").Replace("west", "hidden-second"));
        File.WriteAllText(snapshot, """
            {"resources":{"delivery":{"properties":{
              "routes":[{"name":"hidden-third","capacity":100},{"name":"hidden-first","capacity":10}],
              "stages":["receive","send"]
            }}}}
            """);
        Run(0, "validate", design, "--format", "json");
        Run(1, "test", design, "--snapshot", snapshot, "--report", Local("report.html"),
            "--evidence", Local("evidence.json"), "--format", "json");
        Assert.Contains("設計外の要素", Report("report.html").Root!.Value);
        Assert.Equal(2, Evidence("evidence.json").GetProperty("result").GetProperty("summary").GetProperty("fail").GetInt32());
        foreach (string format in new[] { "html", "test-spec" })
        {
            Run(0, "render", design, "--format", format, "--output", Local(format + ".html"));
            string html = File.ReadAllText(Local(format + ".html"));
            Assert.DoesNotContain("hidden-", html);
            Assert.Contains("[MASKED]", html);
            Assert.Contains("照合キー <strong>name</strong>", html);
            Assert.Contains("順序不問", html);
            Assert.Contains("指定のない配列は順序も検査", html);
            Assert.Contains("<code>/properties/routes</code>", html);
            Assert.DoesNotContain("機密値のため別途確認", html);
        }
        Run(0, "render", design, "--output", Local("design.xlsx"));
        using (var book = new XLWorkbook(Local("design.xlsx")))
        {
            var sheet = book.Worksheet("widgets");
            var rule = Assert.Single(sheet.RowsUsed(), r => r.Cell(1).GetString() == "順序不問");
            Assert.Equal("/properties/routes", rule.Cell(2).GetString());
            Assert.Equal("name", rule.Cell(3).GetString());
            Assert.Contains(sheet.CellsUsed(), cell => cell.GetString().Contains("指定のない配列は順序も検査"));
        }
        using var archive = System.IO.Compression.ZipFile.OpenRead(Local("design.xlsx"));
        foreach (var entry in archive.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.Ordinal)))
        {
            using var reader = new StreamReader(entry.Open());
            Assert.DoesNotContain("hidden-", reader.ReadToEnd());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DiffAndTestUseIdenticalDesignChangesAndSchemas(bool changeRule)
    {
        string Protect(string file) => File.ReadAllText(Sample(file))
            .Replace("east", "hidden-first").Replace("west", "hidden-second")
            .Replace("capacity:", "password: hidden-password, capacity:");
        string before = Protect("keyed-arrays-before.yaml");
        if (changeRule)
            before = before.Replace("key: name", "key: password").Replace("hidden-first, password: hidden-password",
                "hidden-first, password: hidden-other");
        File.WriteAllText(Local("old.yaml"), before);
        File.WriteAllText(Local("new.yaml"), Protect("keyed-arrays.yaml"));
        File.WriteAllText(Local("snapshot.json"), Protect("offline/keyed-arrays.json")
            .Replace("\"capacity\":", "\"password\":\"hidden-password\",\"capacity\":"));
        Run(0, "diff", Local("old.yaml"), Local("new.yaml"), "--report", Local("diff.html"), "--evidence", Local("diff.json"));
        Run(0, "test", Local("new.yaml"), "--snapshot", Local("snapshot.json"), "--baseline", Local("old.yaml"),
            "--report", Local("test.html"), "--evidence", Local("test.json"));
        var design = Evidence("diff.json").GetProperty("design");
        Assert.Equal(design.GetRawText(), Evidence("test.json").GetProperty("design").GetRawText());
        var changes = design.GetProperty("changes").EnumerateArray().ToArray();
        var diff = Report("diff.html");
        var test = Report("test.html");
        string Table(XDocument doc) => doc.Descendants("section").Single(s => s.Attribute("id")?.Value == "changes").Value;
        Assert.Equal(Table(diff), Table(test));
        if (changeRule)
        {
            var rule = Assert.Single(changes, c => c.GetProperty("area").GetString() == "arrayMatching");
            Assert.Equal("changed", rule.GetProperty("kind").GetString());
            Assert.Equal("/properties/routes", rule.GetProperty("path").GetString());
            Assert.Contains("配列の照合規則", Table(diff));
        }
        else
        {
            Assert.Equal("/properties/routes/1/capacity", Assert.Single(changes).GetProperty("path").GetString());
            Assert.Contains("/properties/routes/1/capacity", Table(diff));
        }
    }

    [Fact]
    public void RenderProtectsNestedRuleNamesAndEscapesUntrustedKeysEvenForEmptyArrays()
    {
        string design = Local("design.yaml");
        File.WriteAllText(design, """
            version: "1.0"
            metadata: {project: demo, environment: test}
            target: {provider: azure, subscriptionId: example, resourceGroup: demo}
            resources:
              - id: widget
                name: demo
                type: Example.Provider/widgets
                apiVersion: "2099-01-01"
                expected: {items: [], pair: {name: apiKey, value: {hidden-child: []}}}
                arrayMatching:
                  - {path: /items, key: '=2+2<script>'}
                  - {path: /pair/value/hidden-child, key: hidden-key}
            """);
        foreach (string format in new[] { "html", "test-spec" })
        {
            Run(0, "render", design, "--format", format, "--output", Local(format + ".html"));
            var doc = Report(format + ".html");
            Assert.Contains("=2+2<script>", doc.Root!.Value);
            Assert.Contains("/pair/value", doc.Root.Value);
            Assert.Contains("[MASKED]", doc.Root.Value);
        }
        Run(0, "render", design, "--output", Local("empty.xlsx"));
        using var book = new XLWorkbook(Local("empty.xlsx"));
        var cells = book.Worksheets.SelectMany(w => w.CellsUsed()).ToArray();
        Assert.Contains(cells, c => c.GetString() == "=2+2<script>");
        Assert.DoesNotContain(cells, c => c.HasFormula || c.GetString().Contains("hidden-"));
    }

    [Fact]
    public void ReportsAndEvidenceAreRepeatableAndLinkFailuresToRequirements()
    {
        foreach (string prefix in new[] { "a", "b" })
        {
            string result = Run(1, "test", Sample("targets.yaml"), "--snapshot", Sample("offline/targets-drift.json"),
                "--baseline", Sample("change-history.yaml"), "--report", Local(prefix + ".html"),
                "--evidence", Local(prefix + ".json"), "--format", "json");
            var evidence = Evidence(prefix + ".json");
            Assert.Equal("snapshot", evidence.GetProperty("source").GetString());
            Assert.Equal(result.Trim(), evidence.GetProperty("result").GetRawText());
            var summary = evidence.GetProperty("result").GetProperty("summary");
            Assert.Equal(6, summary.GetProperty("pass").GetInt32());
            Assert.Equal(2, summary.GetProperty("fail").GetInt32());
            Assert.Equal(1, summary.GetProperty("skip").GetInt32());
            var design = evidence.GetProperty("design");
            var logs = Assert.Single(design.GetProperty("resources").EnumerateArray(),
                r => r.GetProperty("resourceId").GetString() == "storage-logs");
            Assert.Equal("AUD-001", logs.GetProperty("requirements")[1].GetString());
            Assert.Equal(0, logs.GetProperty("previousRequirements").GetArrayLength());
            Assert.Contains(design.GetProperty("changes").EnumerateArray(),
                c => c.GetProperty("path").GetString() == "/sku" && c.GetProperty("kind").GetString() == "removed");
            var html = Report(prefix + ".html");
            var alerts = html.Descendants("section").Single(s => (string?)s.Attribute("id") == "alerts");
            Assert.Contains("TAG-001", alerts.Value);
            Assert.Contains("SEC-001", alerts.Value);
            Assert.Contains("MON-001", alerts.Value);
            Assert.Contains("未検証", alerts.Value);
            Assert.DoesNotContain("Standard_ZRS", html.Root!.Value + evidence.GetRawText());
        }
        foreach (string suffix in new[] { ".html", ".json" })
            Assert.Equal(File.ReadAllBytes(Local("a" + suffix)), File.ReadAllBytes(Local("b" + suffix)));
    }

    [Fact]
    public void LabeledReviewLinksEachAlertWithoutChangingResultsOrEvidence()
    {
        string Review(string name, params string[] options) =>
            Run(1, ["test", Sample("targets.yaml"), "--snapshot", Sample("offline/targets-drift.json"),
                "--baseline", Sample("change-history.yaml"), "--format", "json",
                "--report", Local(name + ".html"), "--evidence", Local(name + ".json"), .. options]);

        var catalogs = Directory.CreateDirectory(Local("catalogs"));
        foreach (var file in Directory.GetFiles(Sample("catalogs"), "*.yaml"))
            File.Copy(file, Path.Combine(catalogs.FullName, Path.GetFileName(file)));
        string[] options = ["--catalog", catalogs.FullName, "--catalog-version", "2026.12"];
        var plain = Review("plain");
        Assert.Equal(plain, Review("named", options));
        Assert.Equal(File.ReadAllBytes(Local("plain.json")), File.ReadAllBytes(Local("named.json")));
        Assert.DoesNotContain("Blob の匿名アクセス", Report("plain.html").Root!.Value);
        var html = Report("named.html");
        var alerts = html.Descendants("section").Single(s => (string?)s.Attribute("id") == "alerts");
        var rows = alerts.Descendants("tbody").Elements("tr").ToArray();
        Assert.Equal(3, rows.Length);
        void Check(int number, string id, string requirement, string item, string path, string reason)
        {
            var row = rows[number];
            var link = Assert.Single(row.Descendants("a"));
            Assert.Equal(id, link.Value);
            Assert.Contains(requirement, row.Value);
            var detail = html.Descendants("tr").Single(r => "#" + (string?)r.Attribute("id") == (string?)link.Attribute("href"));
            Assert.Contains(reason, detail.Value);
            foreach (var entry in new[] { row, detail })
            {
                Assert.Contains(item, entry.Value);
                Assert.Contains(path, entry.Value);
            }
        }
        Check(0, "storage-app", "SEC-001", "Blob の匿名アクセス", "/properties/allowBlobPublicAccess", "valueMismatch");
        Check(1, "storage-app", "AVL-001", "追加確認 TAG-001", "$.tags.Owner", "notFound");
        Check(2, "network-monitor", "MON-001", "リソース全体", "除外", "excluded");
        Assert.Contains("最小 TLS バージョン", html.Root!.Value);
        Assert.DoesNotContain("許可しない", html.Root.Value);
        Assert.DoesNotContain("容量", html.Root.Value);
        Assert.Contains("要件全体の合否は判定しません", html.Root.Value);

        string storage = Local("catalogs/storage.catalog.yaml");
        const string original = "Blob の匿名アクセス";
        const string renamed = "匿名読み取りの許可";
        File.WriteAllText(storage, File.ReadAllText(storage).Replace(original, renamed, StringComparison.Ordinal));

        Assert.Equal(plain, Review("renamed", options));
        Assert.Equal(File.ReadAllBytes(Local("named.json")), File.ReadAllBytes(Local("renamed.json")));
        Assert.Equal(html.Root.Value.Replace(original, renamed, StringComparison.Ordinal), Report("renamed.html").Root!.Value);
    }

    [Theory]
    [InlineData("2099-01-01", "ja", true)]
    [InlineData("2099-01-01", "en", false)]
    [InlineData("2099-01-02", "ja", false)]
    public void ReportUsesOnlyMatchingJapaneseNamesAndNeverAppliesApiOrPolicyRules(string api, string lang, bool named)
    {
        File.WriteAllText(Local("display.yaml"), $$"""
            formatVersion: "1.1"
            catalogVersion: demo
            provider: azure
            resourceType: Example.Provider/widgets
            apiVersion: "{{api}}"
            properties:
              - {path: /properties/capacity, type: string}
            policy:
              - {path: /properties/capacity, forbiddenValues: [0]}
            display:
              - path: /properties/capacity
                name: { {{lang}}: '<script>容量 & 数</script>' }
                description: hidden-description
                valueLabels: [{value: 0, label: hidden-value}]
              - {path: /properties/featureEnabled, name: {ja: 'token=hidden-name'} }
            """);
        Run(0, "test", Sample("widgets.yaml"), "--snapshot", Sample("offline/widgets.json"),
            "--report", Local("demo.html"), "--catalog", Local("display.yaml"));
        var doc = Report("demo.html");
        Assert.Equal(named, doc.Root!.Value.Contains("<script>容量 & 数</script>", StringComparison.Ordinal));
        Assert.Contains("/properties/capacity", doc.Root.Value);
        Assert.Contains("/properties/featureEnabled", doc.Root.Value);
    }

    [Fact]
    public void PartialCatalogIsScopedByResourceAndExplicitVersionDuringOneCollection()
    {
        string catalogs = Directory.CreateDirectory(Local("catalogs")).FullName;
        var catalog = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"));
        File.WriteAllText(Path.Combine(catalogs, "old.yaml"), catalog);
        File.WriteAllText(Path.Combine(catalogs, "new.yaml"), catalog.Replace("2026.12", "next").Replace("容量", "上限数"));
        var yaml = File.ReadAllText(Sample("targets.yaml")).Replace("allowBlobPublicAccess: false", "capacity: 1");
        File.WriteAllText(Local("design.yaml"), yaml);
        File.WriteAllText(Local("data.json"), """
            {"resources":{"storage-app":{"properties":{"capacity":0}},"network-monitor":{"properties":{"capacity":0}}}}
            """);
        int calls = 0;
        string RunAzure(params string[] options)
        {
            using var output = new StringWriter();
            Assert.Equal(2, Program.Run(["test", Local("design.yaml"), "--azure", Local("data.json"),
                "--report", Local("review.html"), "--catalog", catalogs, .. options], output, TextWriter.Null,
                (design, data) => { calls++; return Task.FromResult(OfflineTest.Run(design, data)); }));
            return output.ToString();
        }
        Assert.Contains("invalidReviewDesign", RunAzure());
        Assert.Equal(0, calls);
        Assert.Contains("missingResource", RunAzure("--catalog-version", "next"));
        Assert.Equal(1, calls);
        var html = Report("review.html");
        string Section(string id) => html.Descendants("section").Single(s => (string?)s.Attribute("id") == id).Value;
        Assert.Contains("/properties/capacity", Section("r0"));
        Assert.DoesNotContain("上限数", Section("r0"));
        Assert.Contains("リソース全体", Section("r1"));
        Assert.Contains("上限数", Section("r2"));
        Assert.DoesNotContain("容量", html.Root!.Value);
    }

    [Fact]
    public void InvalidCatalogOptionsStopBeforeCollectionAndWrites()
    {
        int calls = 0;
        string[] report = ["--report", Local("review.html")];
        foreach (var options in new string[][]
        {
            ["--catalog", Sample("catalogs")],
            [.. report, "--catalog-version", "2026.12"],
            [.. report, "--catalog", Sample("catalogs"), "--catalog-version", "unknown"],
            [.. report, "--catalog", Sample("invalid-catalog.yaml")],
            [.. report, "--catalog", Local("missing.yaml")]
        })
        {
            using var output = new StringWriter();
            Assert.Equal(2, Program.Run(["test", Sample("widgets.yaml"), "--azure", Sample("offline/widgets.json"),
                "--evidence", Local("result.json"), .. options], output, TextWriter.Null,
                (_, _) => { calls++; return Task.FromResult(ComparisonResult.Error("collectionFailed")); }));
            Assert.False(File.Exists(Local("review.html")));
            Assert.False(File.Exists(Local("result.json")));
        }
        Assert.Equal(0, calls);
    }

    [Fact]
    public void DiffDoesNotRunChecksAndPreservesRemovedResourceRequirements()
    {
        Run(0, "diff", Sample("targets.yaml"), Sample("change-history.yaml"),
            "--report", Local("diff.html"), "--evidence", Local("diff.json"));
        var evidence = Evidence("diff.json");
        Assert.Equal(JsonValueKind.Null, evidence.GetProperty("result").ValueKind);
        var design = evidence.GetProperty("design");
        var removed = design.GetProperty("resources")[1];
        Assert.Equal("storage-app", removed.GetProperty("resourceId").GetString());
        Assert.Equal(JsonValueKind.Null, removed.GetProperty("requirements").ValueKind);
        Assert.Equal("AVL-001", removed.GetProperty("previousRequirements")[0].GetString());
        Assert.Contains("旧版から削除", Report("diff.html").Root!.Value);
    }

    [Fact]
    public void ComparisonUsesLogicalIdsAndTypedValuesAndIgnoresMapOrder()
    {
        var yaml = File.ReadAllText(Sample("widgets.yaml"));
        string With(string fields) => yaml.Replace("capacity: 0", $"data: {{{fields}}}");
        var old = With("'a/b~': [0, null, false, ''], nested: {}, gone: false");
        var same = With("gone: false, nested: {}, 'a/b~': [0.0, null, false, '']");
        Assert.Empty(ReviewPlan.Prepare(same, old)!.Changes!);
        var next = With("'a/b~': [false, '', true], nested: {new: null}").Replace("rg-example", "hidden-new");
        var changes = ReviewPlan.Prepare(next, old)!.Changes!;
        Assert.Contains(new DesignDifference("widget", "expected", "/properties/data/a~1b~0/0", "typeChanged"), changes);
        Assert.Contains(new DesignDifference("widget", "expected", "/properties/data/a~1b~0/1", "typeChanged"), changes);
        Assert.Contains(new DesignDifference("widget", "expected", "/properties/data/a~1b~0/2", "changed"), changes);
        Assert.Contains(new DesignDifference("widget", "expected", "/properties/data/a~1b~0/3", "removed"), changes);
        Assert.Contains(new DesignDifference("widget", "expected", "/properties/data/nested/new", "added"), changes);
        Assert.Contains(new DesignDifference("widget", "target", "/resourceGroup", "changed"), changes);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(changes));
    }

    [Fact]
    public void ReorderingResourcesIsNotAChangeButMovingScopeIs()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml"));
        int start = yaml.IndexOf("  - id: storage-app", StringComparison.Ordinal);
        int second = yaml.IndexOf("  - id: storage-logs", StringComparison.Ordinal);
        string swapped = yaml[..start] + yaml[second..] + "\n" + yaml[start..second];
        Assert.Empty(ReviewPlan.Prepare(swapped, yaml)!.Changes!);
        var change = Assert.Single(ReviewPlan.Prepare(swapped.Replace("rg-data", "new-group"), yaml)!.Changes!);
        Assert.Equal(new DesignDifference("storage-app", "target", "/scope/resourceGroup", "changed"), change);
    }

    [Fact]
    public void SensitiveChangesAreDetectedWithoutDisclosingChildrenOrInputMarkup()
    {
        const string design = """
            version: "1.0"
            metadata: {project: hidden-project, environment: test}
            target: {provider: azure, subscriptionId: hidden-sub, resourceGroup: hidden-group}
            resources:
              - id: '<script>bad</script>'
                name: hidden-name
                type: Example.Provider/widgets
                apiVersion: "2099-01-01"
                design: {purpose: hidden-purpose, requirements: ['A&B', 'token=hidden-req']}
                expected:
                  password: {hidden-child: hidden-value}
                  pair: {name: apiKey, value: {hidden-field: hidden-v}}
                assertions:
                  - {id: check, path: '$.password.hidden', operator: exists}
            """;
        File.WriteAllText(Local("old.yaml"), design.Replace("hidden-value", "hidden-different").Replace("hidden-v}", "hidden-other}"));
        File.WriteAllText(Local("new.yaml"), design);
        File.WriteAllText(Local("snapshot.json"), """
            {"resources":{"<script>bad</script>":{"password":{"hidden-child":"hidden-secret"},
              "pair":{"name":"apiKey","value":{"hidden-field":"hidden-v"}}}}}
            """);
        Run(1, "test", Local("new.yaml"), "--baseline", Local("old.yaml"), "--snapshot", Local("snapshot.json"),
            "--report", Local("review.html"), "--evidence", Local("review.json"));
        var evidence = Evidence("review.json");
        var changes = evidence.GetProperty("design").GetProperty("changes");
        Assert.Equal(2, changes.GetArrayLength());
        Assert.Contains("[MASKED]", evidence.GetRawText());
        Assert.DoesNotContain("$.password.hidden", evidence.GetRawText());
        var html = Report("review.html");
        Assert.Contains("A&B", html.Root!.Value);
        Assert.Contains("[MASKED]", html.Root.Value);
    }

    [Theory]
    [InlineData("storage", "storage", 0)]
    [InlineData("widgets", "widgets", 0)]
    [InlineData("widgets", "storage", 2)]
    public void OptionalBaselineAndGlobalErrors(string design, string snapshot, int expected)
    {
        Run(expected, "test", Sample(design + ".yaml"), "--snapshot", Sample("offline/" + snapshot + ".json"),
            "--report", Local("test.html"), "--evidence", Local("test.json"));
        var evidence = Evidence("test.json");
        Assert.Equal(JsonValueKind.Null, evidence.GetProperty("design").GetProperty("changes").ValueKind);
        Assert.Contains(expected == 2 ? "実行全体" : "すべての検査に合格", Report("test.html").Root!.Value);
    }

    [Fact]
    public void MaskedResourceIdsCannotMergeDifferentRequirements()
    {
        string yaml = File.ReadAllText(Sample("targets.yaml"))
            .Replace("storage-app", "token=hidden-app").Replace("storage-logs", "token=hidden-logs");
        Assert.True(SpecificationValidator.Validate(yaml, "test.yaml").Valid);
        Assert.Null(ReviewPlan.Prepare(yaml, null));
    }

    [Fact]
    public void SkippedOnlyIsIncompleteEvenWhenBaselineMatches()
    {
        string file = Sample("widgets.yaml");
        File.WriteAllText(Local("skipped.json"), """{"resources":{},"skipped":["widget"]}""");
        Run(1, "test", file, "--baseline", file, "--snapshot", Local("skipped.json"),
            "--report", Local("skipped.html"), "--evidence", Local("skipped-review.json"));
        var data = Evidence("skipped-review.json");
        Assert.Empty(data.GetProperty("design").GetProperty("changes").EnumerateArray());
        Assert.Equal("SKIP", data.GetProperty("result").GetProperty("status").GetString());
        var text = Report("skipped.html").Root!.Value;
        Assert.Contains("未検証の対象", text);
        Assert.Contains("変更はありません", text);
    }

    [Fact]
    public void InvalidReviewOrDestinationPreventsCollectionAndOverwrites()
    {
        int attempts = 0;
        File.WriteAllText(Local("existing.json"), "untouched");
        foreach (var (option, path, reason) in new[]
        {
            ("--baseline", Sample("invalid.yaml"), "invalidReviewDesign"),
            ("--evidence", Local("existing.json"), "reportFailed"),
            ("--evidence", Local("bad.txt"), "reportFailed"),
            ("--evidence", "https://hidden-invalid.invalid/a.json", "reportFailed")
        })
        {
            using var writer = new StringWriter();
            Assert.Equal(2, Program.Run(["test", Sample("storage.yaml"), "--azure", Sample("offline/storage.json"),
                "--report", Local("test.html"), option, path], writer, TextWriter.Null,
                (_, _) => { attempts++; return Task.FromResult(ComparisonResult.Error("collectionFailed")); }));
            Assert.Contains(reason, writer.ToString());
            Assert.False(File.Exists(Local("test.html")));
        }
        Assert.Equal(0, attempts);
        Assert.Equal("untouched", File.ReadAllText(Local("existing.json")));
        Run(2, "diff", Sample("storage.yaml"), Sample("widgets.yaml"));
        Run(2, "test", Sample("storage.yaml"), "--snapshot", Sample("offline/storage.json"), "--baseline", Sample("storage.yaml"));
    }
}
