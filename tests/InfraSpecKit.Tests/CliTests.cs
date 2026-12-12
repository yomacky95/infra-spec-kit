using System.Text;
using System.Text.Json;
using InfraSpecKit.Cli;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

public class CliTests
{
    private static readonly JsonSchema Contract = JsonSchema.FromText(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.schema.json")));

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    private static JsonElement ValidateJson(string path, int expectedExit)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["validate", path, "--format", "json"], output, error);
        Assert.Equal(expectedExit, code);
        Assert.Empty(error.ToString());
        var result = JsonSerializer.Deserialize<JsonElement>(output.ToString());
        Assert.True(Contract.Evaluate(result).IsValid, output.ToString());
        Assert.Equal(code == 0, result.GetProperty("valid").GetBoolean());
        return result.GetProperty("diagnostics");
    }

    [Fact]
    public void SamplePassesAndInvalidVersionProducesOneTypeError()
    {
        Assert.Equal(0, ValidateJson(Sample("storage.yaml"), 0).GetArrayLength());
        var error = Assert.Single(ValidateJson(Sample("invalid.yaml"), 1).EnumerateArray());
        Assert.Equal("ISK203", error.GetProperty("code").GetString());
        Assert.Equal("/version", error.GetProperty("path").GetString());
        Assert.Equal("invalid.yaml", error.GetProperty("file").GetString());
    }

    [Fact]
    public void MissingFileIsAnOperationalError()
    {
        var error = Assert.Single(ValidateJson(Sample("does-not-exist.yaml"), 2).EnumerateArray());
        Assert.Equal("ISK001", error.GetProperty("code").GetString());
    }

    [Fact]
    public void Utf8BomIsAllowedAndMalformedBytesAreRejected()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, File.ReadAllText(Sample("storage.yaml")), Encoding.UTF8);
            ValidateJson(path, 0);
            File.WriteAllBytes(path, [0xff, 0xfe, 0x00]);
            ValidateJson(path, 2);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("version: sensitive-value")]
    [InlineData("password: sensitive-value\npassword: anything")]
    [InlineData("a: [sensitive-value")]
    public void InputValuesAreNotEchoed(string yaml)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, yaml);
            Assert.DoesNotContain("sensitive-value", ValidateJson(path, 1).GetRawText());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TextIsDefaultAndUsageErrorsGoToStandardError()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, Program.Run(["validate", "file", "--format", "xml"], output, error));
        Assert.Equal(2, Program.Run(["validate"], output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Usage", error.ToString());
        Assert.Equal(0, Program.Run(["validate", Sample("storage.yaml")], output, error));
        Assert.Contains("storage.yaml: valid", output.ToString());
        Assert.Equal(1, Program.Run(["validate", Sample("invalid.yaml")], output, error));
        Assert.Contains("ISK203 /version", output.ToString());
    }
}
