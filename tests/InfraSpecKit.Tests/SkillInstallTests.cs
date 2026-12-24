using System.Text.RegularExpressions;
using InfraSpecKit.Cli;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class SkillInstallTests : IDisposable
{
    private readonly DirectoryInfo project = Directory.CreateTempSubdirectory();

    public void Dispose() => project.Delete(true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error, (_, _) => throw new InvalidOperationException("Unexpected Azure request"));
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void OnlyTheInstallExampleTracksTheRunningVersion()
    {
        static string Example(string version) => $"""
            ## 実行環境

            以下は公開版 {version} の例。1.3.0 以降で比較できる。
            [NuGet.org の infraspeckit {version}](https://www.nuget.org/packages/infraspeckit/{version})
            dnx infraspeckit@{version} --source https://api.nuget.org/v3/index.json --
            https://example.invalid/1.3.0 and 11.3.0 and 1.3.01

            ## 比較

            公開版 1.3.0 ではパスを使う。dnx infraspeckit@1.3.0 --help
            """;
        const string history = "dnx infraspeckit@1.2.0 --help\n";
        Assert.Equal(Example("1.4.0"), SkillInstaller.UpdateInstallExample(Example("1.3.0"), "1.4.0"));
        Assert.Equal(Example("1.3.0"), SkillInstaller.UpdateInstallExample(Example("1.3.0"), "1.3.0"));
        Assert.Equal(history, SkillInstaller.UpdateInstallExample(history, "1.4.0"));
        Assert.Equal(history + Example("1.4.0"),
            SkillInstaller.UpdateInstallExample(history + Example("1.3.0"), "1.4.0"));
    }

    [Theory]
    [InlineData("codex", ".agents", "$")]
    [InlineData("claude", ".claude", "/")]
    [InlineData("copilot", ".github", "/")]
    public void InstallsPortableSkillWithWorkingInputs(string agent, string folder, string mention)
    {
        var root = Path.Combine(project.FullName, "設計 手順");
        var result = Run("skill", "install", "--agent", agent, "--output", root);
        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        Assert.Contains(mention + "use-infraspeckit", result.Output);
        Assert.Equal(folder, Assert.Single(new DirectoryInfo(root).GetDirectories()).Name);
        string skill = Path.Combine(root, folder, "skills", "use-infraspeckit");
        string markdown = File.ReadAllText(Path.Combine(skill, "SKILL.md"));
        string version = typeof(Program).Assembly.GetName().Version!.ToString(3);
        Assert.Contains($"dnx infraspeckit@{version} ", markdown);
        Assert.Contains($"以下は公開版 {version} の例。", markdown);
        Assert.Contains("1.4.0 では編集案の JSON 出力は使えない。", markdown);
        Assert.Contains($"[NuGet.org の infraspeckit {version}](https://www.nuget.org/packages/infraspeckit/{version})", markdown);
        Assert.StartsWith("---\nname: use-infraspeckit\n", markdown.ReplaceLineEndings("\n"));
        Assert.Equal(agent == "codex", File.Exists(Path.Combine(skill, "agents", "openai.yaml")));
        Assert.True(File.Exists(Path.Combine(skill, "references", "azure.md")));
        foreach (Match link in Regex.Matches(markdown, @"\]\((?!https://)([^)]+)\)"))
        {
            string path = Path.GetFullPath(link.Groups[1].Value, skill);
            Assert.StartsWith(skill + Path.DirectorySeparatorChar, path);
            Assert.True(File.Exists(path), path);
        }
        var samples = Path.Combine(skill, "references", "samples");
        Assert.Contains("catalog plan", markdown);
        string retry = Path.Combine(samples, "widgets-retry.yaml");
        string reviewed = Path.Combine(samples, "reviewed-catalogs");
        var plan = Run("catalog", "plan", retry, "--catalog", Path.Combine(samples, "catalogs"));
        Assert.Equal(1, plan.Code);
        Assert.Contains("/properties/retryCount", plan.Output);
        Assert.Equal(0, Run("catalog", "plan", retry, "--catalog", reviewed).Code);
        Assert.Equal(0, Run("test", retry, "--snapshot", Path.Combine(samples, "offline", "widgets-retry.json")).Code);
        string yaml = Path.Combine(samples, "storage.yaml");
        string html = Path.Combine(root, "design.html");
        Assert.Equal(0, Run("render", yaml, "--format", "html", "--catalog", Path.Combine(samples, "catalogs"),
            "--output", html).Code);
        Assert.Contains("Blob の匿名アクセス", File.ReadAllText(html));
        Assert.Equal(0, Run("test", yaml, "--snapshot", Path.Combine(samples, "offline", "storage.json")).Code);
    }

    [Fact]
    public void PreservesExistingSkillAndUnrelatedFiles()
    {
        string skills = Path.Combine(project.FullName, ".github", "skills");
        string other = Path.Combine(skills, "other", "SKILL.md");
        Directory.CreateDirectory(Path.GetDirectoryName(other)!);
        File.WriteAllText(other, "keep");
        string[] args = ["skill", "install", "--agent", "copilot", "--output", project.FullName];
        Assert.Equal(0, Run(args).Code);
        string skill = Path.Combine(skills, "use-infraspeckit", "SKILL.md");
        File.WriteAllText(skill, "customized");
        var conflict = Run(args);
        Assert.Equal(2, conflict.Code);
        Assert.Contains("Already exists", conflict.Error);
        Assert.Equal("customized", File.ReadAllText(skill));
        Assert.Equal("keep", File.ReadAllText(other));
        Assert.Equal(2, Directory.GetDirectories(skills).Length);
    }

    [Theory]
    [InlineData("1", ".agents")]
    [InlineData("2", ".claude")]
    [InlineData("3", ".github")]
    public void MenuChoosesOnlyOneAgent(string choice, string folder)
    {
        using var input = new StringReader(choice);
        Assert.Equal(0, SkillInstaller.Install(project.FullName, null, input, TextWriter.Null, TextWriter.Null));
        Assert.Equal(folder, Assert.Single(project.GetDirectories()).Name);
    }

    [Fact]
    public void InvalidInputOrHelpDoesNotInstall()
    {
        string path = project.FullName;
        Assert.Equal(0, Run("skill", "install", "--help", "--output", path).Code);
        Assert.Equal(2, Run("skill", "install", "--agent", "other", "--output", path).Code);
        Assert.Equal(2, Run("skill", "install", "--agent", "codex", "--output", "https://example.invalid").Code);
        Assert.Equal(2, Run("skill", "install", "--agent", "codex", "--output", @"\\example.invalid\data").Code);
        Assert.Equal(2, SkillInstaller.Install(path, null, null, TextWriter.Null, TextWriter.Null));
        using var input = new StringReader("4");
        Assert.Equal(2, SkillInstaller.Install(path, null, input, TextWriter.Null, TextWriter.Null));
        Assert.Empty(project.GetFileSystemInfos());
    }

    [Fact]
    public void BlockedPathIsNotReplaced()
    {
        string file = Path.Combine(project.FullName, ".claude");
        File.WriteAllText(file, "original");
        var result = Run("skill", "install", "--agent", "claude", "--output", project.FullName);
        Assert.Equal(2, result.Code);
        Assert.DoesNotContain(project.FullName, result.Error);
        Assert.Equal("original", File.ReadAllText(file));
    }
}
