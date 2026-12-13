using System.Text;
using InfraSpecKit.Cli;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed class LocalFilesTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
    public void Dispose() => directory.Delete(true);

    [Theory]
    [InlineData(@"\\example.invalid\data\design.yaml")]
    [InlineData("//example.invalid/data/design.yaml")]
    [InlineData("https://example.invalid/design.yaml")]
    [InlineData("file:///design.yaml")]
    public void RejectsRemoteSyntaxBeforeAnyReadOrWrite(string path)
    {
        Assert.Throws<ArgumentException>(() => LocalFiles.ReadUtf8(path));
        Assert.Throws<ArgumentException>(() => LocalFiles.DefinitionFiles(path));
        Assert.Throws<ArgumentException>(() => LocalFiles.CheckDestination(path, ".yaml"));
        Assert.Throws<ArgumentException>(() => LocalFiles.Save(path, _ => Assert.Fail("Unexpected write.")));
        foreach (string command in new[] { "validate", "render" })
        {
            using var output = new StringWriter();
            string[] options = command == "validate" ? ["--format", "json"] :
                ["--output", Path.Combine(directory.FullName, "report.xlsx"), "--json"];
            Assert.Equal(2, Program.Run([command, path, .. options], output, TextWriter.Null));
            Assert.Contains("ISK001", output.ToString());
        }
        Assert.Empty(directory.GetFiles());
    }

    [Fact]
    public void OnlyUtf8WithOrWithoutBomIsAccepted()
    {
        string path = Path.Combine(directory.FullName, "design.yaml");
        foreach (bool bom in new[] { true, false })
        {
            File.WriteAllText(path, "設計", new UTF8Encoding(bom));
            Assert.Equal("設計", LocalFiles.ReadUtf8(path));
        }
        File.WriteAllBytes(path, [0xff, 0xfe, 0x41, 0x00]);
        Assert.Throws<DecoderFallbackException>(() => LocalFiles.ReadUtf8(path));
    }

    [Fact]
    public void FailedWritesAndCompetingWritersLeaveNoTemporaryFiles()
    {
        string path = Path.Combine(directory.FullName, "report.html");
        Assert.Throws<InvalidOperationException>(() => LocalFiles.Save(path, stream =>
        {
            stream.WriteByte(42);
            throw new InvalidOperationException();
        }));
        Assert.Empty(directory.GetFiles());
        LocalFiles.CheckDestination(path, ".html");
        Assert.Throws<IOException>(() => LocalFiles.Save(path, stream =>
        {
            stream.WriteByte(42);
            File.WriteAllText(path, "first");
        }));
        Assert.Single(directory.GetFiles());
        Assert.Equal("first", File.ReadAllText(path));
    }
}
