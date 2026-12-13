namespace InfraSpecKit.Cli;

internal static class StarterFiles
{
    internal static int Create(string directory, TextWriter output, TextWriter error)
    {
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(directory);
            LocalFiles.EnsureLocal(directory);
            var path = Path.GetFullPath(directory);
            if (Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any())
            {
                error.WriteLine("Output directory is not empty. Choose a new or empty directory with --output.");
                return 2;
            }
            WritePair(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine("Cannot create starter files. Check the local directory path and write permissions.");
            return 2;
        }

        output.WriteLine("""
            Created design.yaml and snapshot.json. Run these commands inside the output directory:

            infraspeckit validate design.yaml
            infraspeckit render design.yaml --format html --output design.html
            infraspeckit test design.yaml --snapshot snapshot.json

            To see a mismatch, change capacity from 10 to 11 in snapshot.json and run the test again.
            """);
        return 0;
    }

    internal static void WritePair(string path)
    {
        var design = Path.Combine(path, "design.yaml");
        LocalFiles.Save(design, stream => CopySample("design.yaml", stream));
        try
        {
            LocalFiles.Save(Path.Combine(path, "snapshot.json"), stream => CopySample("snapshot.json", stream));
        }
        catch
        {
            // Only roll back a design that this invocation successfully created.
            File.Delete(design);
            throw;
        }
    }

    private static void CopySample(string name, Stream destination)
    {
        using var sample = typeof(StarterFiles).Assembly.GetManifestResourceStream(name)
            ?? throw new IOException("Missing starter file.");
        sample.CopyTo(destination);
    }
}
