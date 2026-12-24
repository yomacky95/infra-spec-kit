using System.Text;
using System.Text.RegularExpressions;

namespace InfraSpecKit.Cli;

internal static class SkillInstaller
{
    private const string Name = "use-infraspeckit";

    internal static int Install(string project, string? agent, TextReader? input, TextWriter output, TextWriter error)
    {
        if (agent is null && input is not null)
        {
            output.WriteLine("Choose an agent: 1) Codex  2) Claude Code  3) GitHub Copilot");
            agent = input.ReadLine()?.Trim().ToLowerInvariant();
        }

        var folder = agent switch
        {
            "1" or "codex" => ".agents",
            "2" or "claude" => ".claude",
            "3" or "copilot" => ".github",
            _ => null
        };
        if (folder is null)
        {
            error.WriteLine("Choose an agent with --agent codex, claude or copilot.");
            return 2;
        }

        bool codex = folder == ".agents";
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(project);
            LocalFiles.EnsureLocal(project);
            string root = Path.GetFullPath(project);
            string home = Path.Combine(root, folder);
            string parent = Path.Combine(home, "skills");
            string destination = Path.Combine(parent, Name);
            foreach (string path in new[] { root, home, parent })
            {
                if (Directory.CreateDirectory(path).Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException();
            }
            if (Path.Exists(destination))
            {
                error.WriteLine($"Already exists: {folder}/skills/{Name}. No files overwritten.");
                return 2;
            }

            // Publish the complete skill at once, without merging into an existing installation.
            string staging = Path.Combine(parent, Path.GetRandomFileName());
            Directory.CreateDirectory(staging);
            try
            {
                Extract(staging, codex);
                Publish(staging, destination);
            }
            catch
            {
                Directory.Delete(staging, recursive: true);
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("Cannot install skill. Check local project path, permissions, links and existing files.");
            return 2;
        }

        output.WriteLine($"Installed {folder}/skills/{Name}/SKILL.md");
        output.WriteLine($"Open the project and try: {(codex ? "$" : "/")}{Name} パラシを作って");
        return 0;
    }

    private static void Publish(string staging, string destination)
    {
        // A transient open handle on Windows can block the rename just after extraction.
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                Directory.Move(staging, destination);
                return;
            }
            catch (IOException) when (OperatingSystem.IsWindows() && attempt < 4 && !Path.Exists(destination))
            {
                Thread.Sleep(50 << attempt);
            }
        }
    }

    internal static string UpdateInstallExample(string text, string version)
    {
        // Scope the four version fields to the installation section, never to release history.
        var heading = Regex.Match(text, @"(?m)^## 実行環境\r?$");
        if (!heading.Success)
            return text;

        int start = heading.Index + heading.Length;
        int end = text.IndexOf("\n## ", start, StringComparison.Ordinal);
        if (end < 0)
            end = text.Length;
        const string number = @"[0-9]+\.[0-9]+\.[0-9]+";
        const string package = @"https://www\.nuget\.org/packages/infraspeckit/";
        string section = Regex.Replace(text[start..end], @"(?<=以下は公開版 )" + number + @"(?= の例。)", version);
        section = Regex.Replace(section, @"\[NuGet\.org の infraspeckit " + number + @"\]\(" + package + number + @"\)",
            $"[NuGet.org の infraspeckit {version}](https://www.nuget.org/packages/infraspeckit/{version})");
        section = Regex.Replace(section, @"(?<=dnx infraspeckit@)" + number + @"(?= --source )", version);
        return text[..start] + section + text[end..];
    }

    private static void Extract(string directory, bool codex)
    {
        var assembly = typeof(SkillInstaller).Assembly;
        const string prefix = "skill/";
        foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal)))
        {
            string relative = name[prefix.Length..];
            if (!codex && relative == "agents/openai.yaml")
                continue;

            string path = Path.Combine(directory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var resource = assembly.GetManifestResourceStream(name) ?? throw new IOException();
            using var target = File.Open(path, FileMode.CreateNew, FileAccess.Write);
            if (relative == "SKILL.md")
            {
                // Localize the repository's links to the bundled copies of the same samples and schema.
                using var reader = new StreamReader(resource);
                string text = reader.ReadToEnd().Replace("](../../../", "](references/", StringComparison.Ordinal);
                // The repository keeps the previous public example until both downloads are verified.
                text = UpdateInstallExample(text, assembly.GetName().Version!.ToString(3));
                target.Write(Encoding.UTF8.GetBytes(text));
            }
            else
                resource.CopyTo(target);
        }
    }
}
