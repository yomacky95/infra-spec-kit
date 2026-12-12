using System.Text.Json;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class TutorialTests
{
    [Fact]
    public void TutorialSnapshotMatchesEveryDeclaredCheckAndPreservesNumericTypes()
    {
        // Only read the example data. Never execute a command from documentation.
        string tutorial = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tutorial.md")).ReplaceLineEndings("\n");
        string block = tutorial.Split("**confirmed.json**", 2)[1].Split("```json\n", 2)[1];
        string sample = block[..block.IndexOf("\n```", StringComparison.Ordinal)];
        string design = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", "targets.yaml"));
        var result = OfflineTest.Run(design, sample);
        Assert.Equal(CheckStatus.PASS, result.Status);
        Assert.Equal(new CheckSummary(9, 0, 0, 0), result.Summary);

        var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, JsonElement>>>(sample)!;
        data["resources"]["network-monitor"] = JsonSerializer.SerializeToElement(new { properties = new { capacity = "10" } });
        var mismatch = OfflineTest.Run(design, JsonSerializer.Serialize(data));
        Assert.Equal(new CheckSummary(8, 1, 0, 0), mismatch.Summary);
        Assert.Contains(mismatch.Checks, c => c.ResourceId == "network-monitor" &&
            c.Path == "/properties/capacity" && c.Reason == "typeMismatch");
    }
}
