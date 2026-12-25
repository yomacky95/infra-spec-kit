using System.Text.Json;
using System.Xml.Linq;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ResultComparisonTests
{
    private void SaveRun(string name, string yaml, string snapshot)
    {
        File.WriteAllText(Local(name + ".yaml"), yaml);
        File.WriteAllText(Local(name + ".json"), snapshot);
        File.WriteAllText(Local(name + ".evidence"), Record(yaml, snapshot));
    }

    private string Manifest(bool replay, params string[] names)
    {
        var runs = names.Select(n =>
        {
            var entry = new Dictionary<string, string> { ["design"] = n + ".yaml", ["evidence"] = n + ".evidence" };
            if (replay)
                entry.Add("snapshot", n + ".json");
            return entry;
        });
        var path = Local("runs.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { runs }));
        return path;
    }

    private string[] Pair(string a, string b) =>
        ["compare-results", Local(a + ".evidence"), Local(b + ".evidence"),
            "--previous-design", Local(a + ".yaml"), "--design", Local(b + ".yaml"), "--format", "json"];

    private static JsonElement Valid(string schema, string json)
    {
        var data = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(TestSchemas.Load(schema).Evaluate(data).IsValid);
        return data;
    }

    private static void CheckLinks(XDocument page, int targets)
    {
        var anchors = page.Descendants().Where(x => x.Attribute("id") != null)
            .ToDictionary(x => x.Attribute("id")!.Value);
        var links = page.Descendants("a").Select(a => a.Attribute("href")!.Value).ToArray();
        foreach (var link in links)
        {
            Assert.StartsWith("#", link);
            Assert.Contains(link[1..], anchors.Keys);
        }
        var rows = links.Where(link => link.Contains("row-")).ToArray();
        Assert.Equal(targets, rows.Length);
        Assert.Equal(targets, rows.Distinct().Count());
        foreach (var row in rows)
        {
            Assert.Matches("^#(i[0-9]+-)?row-[0-9]+$", row);
            Assert.Equal("-1", (string?)anchors[row[1..]].Attribute("tabindex"));
        }
    }

    [Fact]
    public void ReplayAlignsReorderedMembersAndHistoryUsesTheSamePairs()
    {
        var yaml = Read("keyed-arrays.yaml");
        var reordered = yaml.Replace("east, capacity: 10", "temp").Replace("west, capacity: 20", "east, capacity: 10")
            .Replace("temp", "west, capacity: 20");
        var input = Read("offline/keyed-arrays.json");
        SaveRun("a", yaml, input.Replace("\"capacity\": 10", "\"capacity\": 11"));
        SaveRun("b", reordered, input);
        SaveRun("c", reordered, input.Replace("\"capacity\": 20", "\"capacity\": 21"));
        SaveRun("d", reordered, """{"resources":{},"skipped":["delivery"]}""");
        Assert.Equal(6, Parse(Run(1, Pair("a", "b"))).Summary.Incomparable);
        Assert.Empty(Run(2, [.. Pair("a", "b"), "--match-array-keys"]));
        string[] order = ["a", "b", "c", "d"];
        var manifest = Manifest(true, order);
        Valid("history-manifest", File.ReadAllText(manifest));
        var history = Run(1, "compare-history", manifest, "--format", "json", "--match-array-keys",
            "--report", Local("report.html"), "--markdown", Local("notes.md"));
        var data = Valid("result-history", history);
        var intervals = data.GetProperty("intervals");
        Assert.Equal(3, intervals.GetArrayLength());
        Assert.Equal(["FAIL", "PASS", "FAIL", "SKIP"], data.GetProperty("runs").EnumerateArray()
            .Select(run => run.GetProperty("status").GetString()));
        for (int i = 0; i < 3; i++)
        {
            string[] replay = [.. Pair(order[i], order[i + 1]), "--before-snapshot", Local(order[i] + ".json"),
                "--after-snapshot", Local(order[i + 1] + ".json")];
            var single = Run(1, [.. replay, "--match-array-keys", "--markdown", Local($"{i}.md")]);
            Valid("keyed-comparison", single);
            Assert.Equal(single.Trim(), intervals[i].GetRawText());
        }
        var resolved = Assert.Single(intervals[0].GetProperty("changes").EnumerateArray(),
            c => c.GetProperty("kind").GetString() == "resolved");
        Assert.Equal("/properties/routes/0/capacity", resolved.GetProperty("beforePath").GetString());
        Assert.Equal("/properties/routes/1/capacity", resolved.GetProperty("afterPath").GetString());
        Assert.Equal(1, intervals[1].GetProperty("summary").GetProperty("newFailures").GetInt32());
        Assert.Equal(7, intervals[2].GetProperty("summary").GetProperty("incomparable").GetInt32());
        var md = File.ReadAllText(Local("notes.md"));
        var html = File.ReadAllText(Local("report.html"));
        CheckLinks(XDocument.Parse(html), 3);
        Assert.Contains("| 1 → 2 | 0 | 0 | 1 | 3 | 比較不能 2行・論理 ID 1件", md);
        Assert.Contains("| 2 → 3 | 1 | 0 | 0 | 3 | 比較不能 2行・論理 ID 1件", md);
        Assert.Contains("比較不能 7行・論理 ID 1件", md);
        Assert.Contains("比較不能 7行・論理 ID 1件", html);
        Assert.DoesNotMatch("east|west", history + md + html);
        Assert.DoesNotMatch("delivery|capacity|routes|\\.yaml|\\.json", md);
        File.WriteAllText(Local("c.json"), input);
        RejectHistory(manifest, "--match-array-keys");
    }

    private void RejectHistory(string list, params string[] options)
    {
        Assert.Empty(Run(2, ["compare-history", list, "--report", Local("failed.html"),
            "--markdown", Local("failed.md"), .. options]));
        Assert.False(File.Exists(Local("failed.html")));
        Assert.False(File.Exists(Local("failed.md")));
    }

    [Fact]
    public void HistoryKeepsErrorsAndNeverBridgesAnUnknownInterval()
    {
        var yaml = Read("widgets.yaml");
        var good = Read("offline/widgets.json");
        SaveRun("a", yaml, good);
        SaveRun("b", yaml, "{}");
        SaveRun("c", yaml, good.Replace("\"capacity\": 0", "\"capacity\": 3"));
        var list = Manifest(false, "c", "b", "a");
        var data = Valid("result-history", Run(2, "compare-history", list, "--format", "json",
            "--report", Local("err.html"), "--markdown", Local("err.md")));
        var intervals = data.GetProperty("intervals");
        Assert.Equal(Run(2, Pair("c", "b")).Trim(), intervals[0].GetRawText());
        Assert.Equal(Run(2, Pair("b", "a")).Trim(), intervals[1].GetRawText());
        var text = File.ReadAllText(Local("err.md"));
        Assert.Contains("実行全体 1行", text);
        Assert.Contains("ERROR を含む", text);
        CheckLinks(XDocument.Load(Local("err.html")), 4);
        RejectHistory(Manifest(true, "c", "b", "a"));
        Assert.Contains("Run 1 | PASS", Run(0, "compare-history", Manifest(false, "a", "a", "a")));
        Assert.Contains("Interval 2 -> 3", Run(1, "compare-history", Manifest(false, "c", "a", "c")));
    }

    [Fact]
    public void InvalidListsAndOccupiedDestinationsDoNotLeavePartialReports()
    {
        SaveRun("a", Read("widgets.yaml"), Read("offline/widgets.json"));
        RejectHistory(Manifest(false, "a", "a"));
        var path = Manifest(false, "a", "a", "a");
        RejectHistory(path, "--match-array-keys");
        string valid = File.ReadAllText(path);
        foreach (string invalid in new[]
        {
            valid.Replace("\"runs\":", "\"runs\":[],\"runs\":"),
            valid.Replace("\"design\":", "\"design\":\"a.yaml\",\"design\":"),
            valid.Replace("\"design\":", "\"extra\":1,\"design\":"),
            valid.Replace("a.yaml", "https://hidden-host/x"), valid.Replace("a.yaml", "../a.yaml"),
            valid.Insert(valid.LastIndexOf('}'), ",\"extra\":1"),
            valid.Insert(valid.IndexOf("design", StringComparison.Ordinal) - 1, "\"snapshot\":\"a.json\",")
        })
        {
            File.WriteAllText(path, invalid);
            RejectHistory(path);
        }
        path = Manifest(false, "a", "a", "a");
        File.WriteAllText(Local("used.md"), "original");
        foreach (var destination in new[] { "used.md", "bad.txt" })
        {
            Assert.Empty(Run(2, "compare-history", path, "--report", Local("unused.html"), "--markdown", Local(destination)));
            Assert.Empty(Run(2, [.. Pair("a", "a"), "--markdown", Local(destination)]));
            Assert.False(File.Exists(Local("unused.html")));
        }
        Assert.Equal("original", File.ReadAllText(Local("used.md")));
        File.WriteAllText(Local("a.evidence"), File.ReadAllText(Local("a.evidence")).Replace("\"snapshot\"", "\"azure\""));
        RejectHistory(path);
    }

    [Fact]
    public void DistinctIdsAndRedactedPathsAreIndependentOfRowsAndPresentation()
    {
        var yaml = Read("widgets.yaml");
        var input = Read("offline/widgets.json");
        SaveRun("a", yaml, input);
        SaveRun("b", yaml, SkipWidget);
        SaveRun("target", yaml.Replace("widget-one", "different"), input);
        foreach (var (name, rows) in new[] { ("a", 0), ("b", 3), ("target", 2) })
        {
            var result = Parse(Run(rows > 0 ? 1 : 0, [.. Pair("a", name), "--report", Local(name + ".html"),
                "--catalog", Sample("catalogs")]));
            Assert.Equal(rows, result.Summary.Incomparable);
            var page = XDocument.Load(Local(name + ".html"));
            CheckLinks(page, rows > 0 ? 1 : 0);
            Assert.Contains($"比較不能 {rows}行・論理 ID {(rows > 0 ? 1 : 0)}件", page.Root!.Value);
        }
        var parts = yaml.Split("  - id: widget");
        var three = parts[0] + string.Join("\n", new[] { "widget", "Widget", "other" }
            .Select(id => $"  - id: {id}" + parts[1].Replace("widget-one", $"{id}-one")));
        var snapshot = """{"resources":{"widget":{},"Widget":{},"other":{}}}""".Replace("{}", """{"properties":{"capacity":0,"featureEnabled":false}}""");
        SaveRun("three", three, snapshot);
        SaveRun("changed", three.Replace("capacity: 0", "capacity: 1"), snapshot);
        var manifest = Manifest(false, "three", "changed", "three");
        Run(1, "compare-history", manifest, "--report", Local("three.html"));
        var multiple = XDocument.Load(Local("three.html"));
        CheckLinks(multiple, 6);
        Assert.Contains("比較不能 3行・論理 ID 3件", multiple.Root!.Value);
        SaveRun("protected", yaml.Replace("capacity: 0", "password: {hidden-a: 1, hidden-b: 2}"),
            input.Replace("\"capacity\": 0", "\"password\":{\"hidden-a\":1}"));
        Run(1, [.. Pair("protected", "protected"), "--report", Local("masked.html")]);
        var masked = File.ReadAllText(Local("masked.html"));
        Assert.Contains("比較不能 4行・論理 ID 1件", masked);
        Assert.DoesNotContain("hidden-", masked);
    }

    [Theory]
    [InlineData("password=hidden-id", true)]
    [InlineData("@team<x>|[label](file)", false)]
    public void MarkdownContainsNoUserTextAndHtmlLinksUseOnlyIndexes(string id, bool masked)
    {
        var yaml = Read("widgets.yaml").Replace("id: widget", $"id: '{id}'");
        var input = Read("offline/widgets.json").Replace("\"widget\"", $"\"{id}\"");
        SaveRun("special", yaml, input);
        SaveRun("skip", yaml, SkipWidget.Replace("\"widget\"", $"\"{id}\""));
        Run(1, [.. Pair("special", "skip"), "--report", Local("check.html"), "--markdown", Local("check.md")]);
        var html = File.ReadAllText(Local("check.html"));
        CheckLinks(XDocument.Parse(html), 1);
        Assert.DoesNotMatch("hidden-|<x>", html);
        Assert.Contains(masked ? "論理 ID 0件　識別不能 3行" : "@team&lt;x&gt;", html);
        Assert.DoesNotMatch("hidden-|team|label|special|<x>|widget|\\[MASKED\\]", File.ReadAllText(Local("check.md")));
    }

    [Fact]
    public void KeysCannotBridgeReplacementsChangesOrInvalidRuns()
    {
        var yaml = Read("keyed-arrays.yaml");
        var input = Read("offline/keyed-arrays.json");
        var drift = input.Replace("\"capacity\": 10", "\"capacity\": 11");
        static ReplayedRun Verified(string design, string actual) => new(RunSnapshot(design, actual), actual);
        var first = Verified(yaml, drift);
        var replaced = ResultComparison.CompareByKey(first, Verified(yaml.Replace("east", "north"), input.Replace("east", "north")));
        Assert.Equal(0, replaced.Summary.Resolved);
        Assert.All(replaced.Changes.Where(c => c.Path.Contains("routes/0")), c => Assert.True(c.Before is null || c.After is null));
        var changed = ResultComparison.CompareByKey(first, Verified(yaml.Replace("capacity: 10", "capacity: 11"), drift));
        Assert.Contains(changed.Changes, c => c.Reason == "definitionChanged");
        Assert.Equal(0, changed.Summary.Resolved);
        foreach (var (a, b) in new[]
        {
            (yaml.Replace("delivery-demo", "other"), input),
            (yaml.Replace("name: east", "code: east").Replace("name: west", "code: west").Replace("key: name", "key: code"),
                input.Replace("name", "code")),
            (yaml.Replace("east", "password=hidden-value"), input.Replace("east", "password=hidden-value"))
        })
            Assert.Equal(0, ResultComparison.CompareByKey(first, Verified(a, b)).Summary.Resolved);
        foreach (var invalid in new[] { input.Replace("east", "west"), input.Replace("name", "unknown") })
            Assert.Throws<InvalidDataException>(() => Verified(yaml, invalid));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NestedMembersNeedEveryAncestorRule(bool parent)
    {
        var yaml = Read("keyed-arrays.yaml")
            .Replace("capacity: 10", "sub: [{id: a, size: 1}]");
        yaml = yaml.ReplaceLineEndings("\n").Replace("      - path: /properties/routes\n        key: name", "")
            .Replace("arrayMatching:", "arrayMatching:\n      - {path: /properties/routes/0/sub, key: id}" +
                (parent ? "\n      - {path: /properties/routes, key: name}" : ""));
        var input = """{"resources":{"delivery":{"properties":{"routes":[{"name":"east","sub":[{"id":"a","size":1}]},{"name":"west","capacity":20}],"stages":["receive","send"]}}}}""";
        var drift = input.Replace("\"size\":1", "\"size\":2");
        var result = ResultComparison.CompareByKey(new(RunSnapshot(yaml, drift), drift), new(RunSnapshot(yaml, input), input));
        Assert.Equal(parent ? 1 : 0, result.Summary.Resolved);
    }
}
