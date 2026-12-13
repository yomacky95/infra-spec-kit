using System.Text.Json;
using InfraSpecKit.Cli;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class InitTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();

    public void Dispose() => directory.Delete(true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error, (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        return (code, output.ToString(), error.ToString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StarterWorksOfflineAndOnlyTheChangedSettingFails(bool existing)
    {
        string path = existing ? directory.FullName : Path.Combine(directory.FullName, "新規 demo", "one");
        var result = Run("init", "--output", path);
        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        Assert.Contains("validate design.yaml", result.Output);
        Assert.Contains("render design.yaml --format html --output design.html", result.Output);
        Assert.Contains("test design.yaml --snapshot snapshot.json", result.Output);
        Assert.Equal(2, Directory.GetFileSystemEntries(path).Length);

        string design = Path.Combine(path, "design.yaml");
        string snapshot = Path.Combine(path, "snapshot.json");
        string report = Path.Combine(path, "design.html");
        Assert.Equal(0, Run("validate", design).Code);
        Assert.Equal(0, Run("render", design, "--format", "html", "--output", report).Code);
        Assert.Contains("/properties/capacity", File.ReadAllText(report));
        var pass = Run("test", design, "--snapshot", snapshot);
        Assert.Equal(0, pass.Code);
        Assert.Contains("PASS 2 FAIL 0 ERROR 0 SKIP 0", pass.Output);

        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(snapshot))!;
        json["resources"]!["orders"]!["properties"]!["capacity"] = 11;
        File.WriteAllText(snapshot, json.ToJsonString());
        var fail = Run("test", design, "--snapshot", snapshot, "--format", "json");
        Assert.Equal(1, fail.Code);
        var checks = JsonSerializer.Deserialize<JsonElement>(fail.Output).GetProperty("checks");
        var mismatch = Assert.Single(checks.EnumerateArray(), x => x.GetProperty("status").GetString() == "FAIL");
        Assert.Equal("/properties/capacity", mismatch.GetProperty("path").GetString());
        Assert.Equal("valueMismatch", mismatch.GetProperty("reason").GetString());
    }

    [Theory]
    [InlineData("design.yaml")]
    [InlineData("snapshot.json")]
    [InlineData(".keep")]
    public void NonEmptyDirectoryIsUntouched(string name)
    {
        var file = Path.Combine(directory.FullName, name);
        File.WriteAllText(file, "private content");
        var result = Run("init", "--output", directory.FullName);
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.Contains("not empty", result.Error);
        Assert.DoesNotContain("private content", result.Error);
        Assert.Equal(file, Assert.Single(Directory.GetFileSystemEntries(directory.FullName)));
        Assert.Equal("private content", File.ReadAllText(file));
    }

    [Fact]
    public void CollisionDuringSecondWriteRollsBackOnlyNewFiles()
    {
        var snapshot = Path.Combine(directory.FullName, "snapshot.json");
        File.WriteAllText(snapshot, "other writer");
        Assert.Throws<IOException>(() => StarterFiles.WritePair(directory.FullName));
        Assert.Equal(snapshot, Assert.Single(Directory.GetFileSystemEntries(directory.FullName)));
        Assert.Equal("other writer", File.ReadAllText(snapshot));
    }

    [Fact]
    public void FileBlockingDirectoryCreationIsPreserved()
    {
        var blocker = Path.Combine(directory.FullName, "blocked");
        File.WriteAllText(blocker, "unrelated");
        var result = Run("init", "--output", Path.Combine(blocker, "demo"));
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.Contains("Cannot create", result.Error);
        Assert.DoesNotContain(directory.FullName, result.Error);
        Assert.Equal("unrelated", File.ReadAllText(blocker));
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("https://example.invalid/demo")]
    [InlineData(@"\\example.invalid\share\demo")]
    [InlineData("file:///demo")]
    public void InvalidDestinationsAreRejected(string path)
    {
        var result = Run("init", "--output", path);
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void HelpAndIncorrectOptionsDoNotWrite()
    {
        var help = Run("init", "--help", "--output", directory.FullName);
        Assert.Equal(0, help.Code);
        Assert.Contains("--output", help.Output);
        Assert.Equal(2, Run("init", "--output").Code);
        Assert.Equal(2, Run("init", "--output", directory.FullName, "--force").Code);
        Assert.Empty(directory.GetFileSystemInfos());
    }
}
