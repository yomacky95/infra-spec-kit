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
        Assert.Contains($"dnx infraspeckit@{typeof(Program).Assembly.GetName().Version!.ToString(3)} ", markdown);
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
