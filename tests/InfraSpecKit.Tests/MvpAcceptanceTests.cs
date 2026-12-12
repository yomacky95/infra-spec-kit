using System.Diagnostics;
using System.Text.Json;
using ClosedXML.Excel;
using InfraSpecKit.Cli;
using Json.Schema;
using Xunit;

namespace InfraSpecKit.Tests;

// Exercise the built CLI as a separate process from an empty working directory.
// The assertions are also the behavior expected of future distribution formats.
public sealed class MvpAcceptanceTests : IDisposable
{
    private static readonly JsonSchema Contract = JsonSchema.FromText(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.schema.json")));

    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private static string Sample(string path) => Path.Combine(AppContext.BaseDirectory, "samples", path);
    public void Dispose() => Directory.Delete(directory, recursive: true);

    private async Task<JsonElement> Run(int exit, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        foreach (string arg in args)
            start.ArgumentList.Add(arg);

        using var process = Process.Start(start)!;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        Assert.Empty(await stderr);
        string json = await stdout;
        Assert.Equal(exit, process.ExitCode);
        var result = JsonSerializer.Deserialize<JsonElement>(json);
        Assert.True(Contract.Evaluate(result).IsValid, json);
        Assert.Equal(exit == 0, result.GetProperty("valid").GetBoolean());
        return result;
    }

    [Theory]
    [InlineData("storage", false, "storageAccounts", "B13", "/sku/name")]
    [InlineData("storage", true, "ストレージ アカウント", "C12", "標準・ゾーン冗長（ZRS）")]
    [InlineData("widgets", false, "widgets", "C7", "0")]
    [InlineData("widgets", true, "widgets", "B7", "容量")]
    [InlineData("targets", true, "管理対象一覧", "D5", "rg-monitoring")]
    [InlineData("mixed-targets", true, "管理対象一覧", "D8", "east")]
    [InlineData("change-history", true, "変更履歴", "B4", "1.3")]
    public async Task ValidateThenRender(string sample, bool catalog, string sheet, string cell, string value)
    {
        string file = Sample(sample + ".yaml");
        string[] options = catalog ? ["--catalog", Sample("catalogs")] : [];
        var validation = await Run(0, ["validate", file, "--format", "json", .. options]);
        var render = await Run(0, ["render", file, "--output", "reports/sample.xlsx", "--json", .. options]);
        Assert.True(JsonElement.DeepEquals(validation, render));
        Assert.Equal(catalog, render.TryGetProperty("catalogs", out _));
        using var workbook = new XLWorkbook(Path.Combine(directory, "reports", "sample.xlsx"));
        Assert.Equal(value, workbook.Worksheet(sheet).Cell(cell).GetString());
        Assert.True(workbook.Worksheets.Contains("設計概要"));
        Assert.True(workbook.Worksheets.Contains("API参照"));
    }

    [Theory]
    [InlineData("invalid.yaml", null, 1, "ISK203")]
    [InlineData("widgets.yaml", "invalid-catalog.yaml", 1, "ISK301")]
    [InlineData("invalid-policy.yaml", "catalogs", 1, "ISK405")]
    [InlineData("widgets.yaml", "missing.yaml", 2, "ISK001")]
    public async Task RejectWithoutCreatingWorkbook(string input, string? catalog, int exit, string code)
    {
        string file = Sample(input);
        string[] options = catalog is null ? [] : ["--catalog", Sample(catalog)];
        var validation = await Run(exit, ["validate", file, "--format", "json", .. options]);
        var render = await Run(exit, ["render", file, "--output", "invalid.xlsx", "--json", .. options]);
        Assert.True(JsonElement.DeepEquals(validation, render));
        Assert.Contains(render.GetProperty("diagnostics").EnumerateArray(), d => d.GetProperty("code").GetString() == code);
        Assert.Empty(Directory.EnumerateFileSystemEntries(directory));
    }
}
