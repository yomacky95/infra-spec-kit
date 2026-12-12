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

    private static JsonElement ValidateJson(string path, int expectedExit) =>
        ResultJson(path, expectedExit).GetProperty("diagnostics");

    private static JsonElement ResultJson(string path, int expectedExit, params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(["validate", path, "--format", "json", .. options], output, error);
        Assert.Equal(expectedExit, code);
        Assert.Empty(error.ToString());
        var result = JsonSerializer.Deserialize<JsonElement>(output.ToString());
        Assert.True(Contract.Evaluate(result).IsValid, output.ToString());
        Assert.Equal(code == 0, result.GetProperty("valid").GetBoolean());
        return result;
    }

    [Fact]
    public void OptionalCatalogPreservesOriginalJsonAndReportsCoverageWhenSupplied()
    {
        var path = Sample("storage.yaml");
        Assert.Equal("""{"valid":true,"diagnostics":[]}""", ResultJson(path, 0).GetRawText());
        var result = ResultJson(path, 0, "--catalog", Sample("catalogs"), "--catalog-version", "2026.12");
        var match = Assert.Single(result.GetProperty("catalogs").EnumerateArray());
        Assert.Equal("matched", match.GetProperty("status").GetString());
        Assert.Equal("storage.catalog.yaml", match.GetProperty("file").GetString());
        Assert.Equal("2026.12", match.GetProperty("catalogVersion").GetString());
        Assert.Equal(["/location", "/kind", "/sku/name", "/properties/minimumTlsVersion"],
            match.GetProperty("unregisteredPaths").EnumerateArray().Select(p => p.GetString()));
        Assert.DoesNotContain("japaneast", result.GetRawText());
    }

    [Theory]
    [InlineData("invalid-catalog.yaml", 1, "ISK301")]
    [InlineData("no-definition.yaml", 2, "ISK001")]
    [InlineData("https://example.invalid/catalog.yaml", 2, "ISK001")]
    public void ExplicitCatalogErrorsNeverFallBack(string catalog, int exit, string code)
    {
        var result = ResultJson(Sample("widgets.yaml"), exit, "--catalog",
            catalog.Contains("://") ? catalog : Sample(catalog));
        Assert.False(result.TryGetProperty("catalogs", out _));
        var diagnostic = Assert.Single(result.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal(code, diagnostic.GetProperty("code").GetString());
        Assert.Equal(Path.GetFileName(catalog), diagnostic.GetProperty("file").GetString());
    }

    [Fact]
    public void FileSelectionReportsUnmatchedTypesAndMissingEditions()
    {
        string path = Sample("widgets.yaml");
        string catalog = Sample("catalogs/storage.catalog.yaml");
        var unmatched = ResultJson(path, 0, "--catalog", catalog).GetProperty("catalogs")[0];
        Assert.Equal("notFound", unmatched.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, unmatched.GetProperty("file").ValueKind);
        var missing = ResultJson(path, 1, "--catalog", catalog, "--catalog-version", "absent");
        Assert.Equal("ISK305", missing.GetProperty("diagnostics")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void DirectoryIsLocalNonRecursiveAndDeterministic()
    {
        string dir = Directory.CreateTempSubdirectory().FullName;
        string spec = Sample("widgets.yaml");
        JsonElement Run(int exit) => ResultJson(spec, exit, "--catalog", dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "ignored.txt"), "[");
            Directory.CreateDirectory(Path.Combine(dir, "nested"));
            File.WriteAllText(Path.Combine(dir, "nested", "ignored.yaml"), "[");
            Assert.Equal("ISK304", Run(1).GetProperty("diagnostics")[0].GetProperty("code").GetString());
            string yaml = File.ReadAllText(Sample("catalogs/widgets.catalog.yaml"));
            File.WriteAllText(Path.Combine(dir, "z.YML"), yaml, Encoding.UTF8);
            Assert.Equal("matched", Run(0).GetProperty("catalogs")[0].GetProperty("status").GetString());
            File.WriteAllText(Path.Combine(dir, "a.yaml"), yaml);
            var conflict = Assert.Single(Run(1).GetProperty("diagnostics").EnumerateArray());
            Assert.Equal("ISK303", conflict.GetProperty("code").GetString());
            Assert.Equal("z.YML", conflict.GetProperty("file").GetString());
            File.WriteAllBytes(Path.Combine(dir, "a.yaml"), [0xff]);
            Assert.Equal("ISK001", Run(2).GetProperty("diagnostics")[0].GetProperty("code").GetString());
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void TextNamesTheCatalogAndVersionRequiresAnInput()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        string path = Sample("widgets.yaml");
        Assert.Equal(2, Program.Run(["validate", path, "--catalog-version", "1"], output, error));
        Assert.Contains("Usage", error.ToString());
        Assert.Empty(output.ToString());
        Assert.Equal(1, Program.Run(["validate", path, "--catalog", Sample("invalid-catalog.yaml")], output, error));
        Assert.Contains("invalid-catalog.yaml(9,5): ISK301", output.ToString());
        Assert.Equal(0, Program.Run(["validate", path, "--catalog", Sample("catalogs")], output, error));
        Assert.Contains("matched widgets.catalog.yaml (2026.12)", output.ToString());
        Assert.Contains("Unregistered: /properties/featureEnabled", output.ToString());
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
