using System.Text;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli;

// Keep path checks at the I/O boundary, including calls from validate and render.
internal static class LocalFiles
{
    internal static string ReadUtf8(string path)
    {
        EnsureLocal(path);
        var bytes = File.ReadAllBytes(path);
        var bom = Encoding.UTF8.Preamble;
        return new UTF8Encoding(false, true).GetString(bytes.AsSpan().StartsWith(bom) ? bytes.AsSpan(bom.Length) : bytes);
    }

    internal static void EnsureLocal(string path)
    {
        if (path.Replace('\\', '/').StartsWith("//", StringComparison.Ordinal) ||
            path.Contains("://", StringComparison.Ordinal))
            throw new ArgumentException("Use a local path.");
    }

    internal static List<CatalogSource> ReadCatalogs(string path, out string reading)
    {
        var sources = new List<CatalogSource>();
        reading = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        foreach (var input in DefinitionFiles(path))
        {
            reading = Path.GetFileName(input);
            sources.Add(new(reading, ReadUtf8(input)));
        }
        return sources;
    }

    internal static IEnumerable<string> DefinitionFiles(string path)
    {
        EnsureLocal(path);
        if (!Directory.Exists(path))
            return [path];

        return Directory.EnumerateFiles(path)
            .Where(p => Path.GetExtension(p).Equals(".yaml", StringComparison.OrdinalIgnoreCase)
                || Path.GetExtension(p).Equals(".yml", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal);
    }

    internal static void CheckDestination(string destination, string extension)
    {
        EnsureLocal(destination);
        if (!Path.GetExtension(destination).Equals(extension, StringComparison.OrdinalIgnoreCase)
            || File.Exists(destination) || Directory.Exists(destination))
            throw new IOException();
    }

    internal static void SaveCatalogs(string directory, IReadOnlyList<CatalogSource> files)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        EnsureLocal(directory);
        string path = Path.GetFullPath(directory);
        if (Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any())
            throw new IOException();

        var created = new List<string>();
        try
        {
            foreach (var file in files)
            {
                if (file.File != Path.GetFileName(file.File))
                    throw new IOException();
                string destination = Path.Combine(path, file.File);
                Save(destination, stream => stream.Write(Encoding.UTF8.GetBytes(file.Yaml)));
                created.Add(destination);
            }
        }
        catch
        {
            foreach (string destination in created)
                File.Delete(destination);
            throw;
        }
    }

    internal static void Save(string destination, Action<Stream> write)
    {
        EnsureLocal(destination);
        string path = Path.GetFullPath(destination);
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string temp = Path.Combine(directory, Path.GetRandomFileName());
        var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        try
        {
            using (stream)
                write(stream);
            File.Move(temp, path);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }
}
