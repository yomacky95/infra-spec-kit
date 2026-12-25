using System.CommandLine;
using System.Text.Json;
using InfraSpecKit.Cli.Azure;
using InfraSpecKit.Cli.Html;
using InfraSpecKit.Core;
using InfraSpecKit.Excel;
using static InfraSpecKit.Cli.LocalFiles;

namespace InfraSpecKit.Cli;

public static class Program
{
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter error) =>
        Run(args, output, error, (yaml, bindings) => ArmTest.RunAsync(yaml, bindings));

    internal static int Run(string[] args, TextWriter output, TextWriter error,
        Func<string, string, Task<ComparisonResult>> azureTest)
    {
        var directory = new Option<string>("--output")
        {
            Description = "New or empty local directory (default: current directory).",
            DefaultValueFactory = _ => "."
        };
        var init = new Command("init", "Create design.yaml and snapshot.json for an offline test. Example: infraspeckit init --output demo")
            { directory };
        init.SetAction(parse => StarterFiles.Create(parse.GetValue(directory)!, output, error));

        var agent = new Option<string>("--agent")
        {
            Description = "codex, claude (Claude Code), or copilot (GitHub Copilot). Omit to choose in a terminal."
        };
        agent.AcceptOnlyFromAmong(StringComparer.Ordinal, "codex", "claude", "copilot");
        var project = new Option<string>("--output")
        {
            Description = "Local project root (default: current directory).",
            DefaultValueFactory = _ => "."
        };
        var install = new Command("install", "Install the bundled use-infraspeckit skill in a project without overwriting files.")
            { agent, project };
        install.SetAction(parse => SkillInstaller.Install(parse.GetValue(project)!, parse.GetValue(agent),
            Console.IsInputRedirected ? null : Console.In, output, error));
        var skill = new Command("skill", "Set up AI agent skills for this project.") { install };

        var file = new Argument<string>("file");
        var catalogDirectory = new Option<string>("--output") { Required = true, Description = "New or empty local directory." };
        var scaffold = new Command("scaffold", "Create editable display catalogs from a local design without copying values.")
            { file, catalogDirectory };
        scaffold.SetAction(parse => Scaffold(parse.GetValue(file)!, parse.GetValue(catalogDirectory)!, output, error));
        var catalogs = new Command("catalog", "Work with local resource catalogs.") { scaffold };
        var format = new Option<string>("--format") { DefaultValueFactory = _ => "text" };
        format.AcceptOnlyFromAmong(StringComparer.Ordinal, "text", "json");
        var catalog = new Option<string>("--catalog")
        {
            Description = "Local YAML file or directory with API, display and policy definitions."
        };
        var version = new Option<string>("--catalog-version")
        {
            Description = "Select an exact catalog version. Requires --catalog."
        };
        var coverage = new Command("coverage", "List report paths missing a Japanese display name. Requires --catalog.")
            { file, catalog, version, format };
        var plan = new Command("plan", "List display entries to add, update or review without writing files. Requires --catalog.")
            { file, catalog, version, format };
        foreach (var command in new[] { coverage, plan })
        {
            command.Validators.Add(result =>
            {
                if (result.GetValue(catalog) is null)
                    result.AddError("Specify a catalog file or directory with --catalog.");
            });
            catalogs.Add(command);
        }
        CatalogEditPlan ReadPlan(ParseResult parse) =>
            ReadCatalogPlan(parse.GetValue(file)!, parse.GetValue(catalog)!, parse.GetValue(version));
        coverage.SetAction(parse => Coverage(ReadPlan(parse).ToCoverage(), parse.GetValue(format)!, output));
        plan.SetAction(parse => WriteCatalogPlan(ReadPlan(parse), parse.GetValue(format)!, output, error));
        var strict = new Option<bool>("--strict")
        {
            Description = "Reject unregistered paths, unknown types and API version mismatches. Requires --catalog."
        };
        var providers = new Option<string>("--providers") { Description = "Local provider display YAML file or directory (1.1)." };
        var includeIds = new Option<bool>("--include-scope-ids") { Description = "Show scope identifiers in the report (1.1)." };
        var validate = new Command("validate", "Validate YAML structure, target references and unique IDs.")
            { file, format, catalog, version, strict, providers };
        validate.SetAction(parse => Validate(parse.GetValue(file)!, parse.GetValue(format)!,
            parse.GetValue(catalog), parse.GetValue(version), parse.GetValue(strict), output, parse.GetValue(providers)));
        var snapshot = new Option<string>("--snapshot") { Description = "Local JSON responses by resource ID." };
        var preflight = PreflightCommand.Create(file, snapshot, format, output);
        var destination = new Option<string>("--output") { Required = true, Description = "New local .xlsx or .html file." };
        var kind = new Option<string>("--format") { DefaultValueFactory = _ => "xlsx" };
        kind.AcceptOnlyFromAmong(StringComparer.Ordinal, "xlsx", "html", "test-spec");
        var json = new Option<bool>("--json") { Description = "Write diagnostics as JSON." };
        var earlier = new Option<string>("--baseline")
        {
            Description = "Compare this earlier YAML to <file> in xlsx, html or test-spec. Design only, no tests or cloud access."
        };
        var render = new Command("render", "Validate the specification and write an Excel workbook, HTML design or HTML test specification.")
            { file, kind, destination, catalog, version, strict, providers, includeIds, json, earlier };
        render.SetAction(parse => Validate(parse.GetValue(file)!, parse.GetValue(json) ? "json" : "text",
            parse.GetValue(catalog), parse.GetValue(version), parse.GetValue(strict), output,
            parse.GetValue(providers), parse.GetValue(destination), parse.GetValue(includeIds), parse.GetValue(kind)!, parse.GetValue(earlier)));
        var azure = new Option<string>("--azure") { Description = "Read explicit ARM IDs from a local JSON mapping using Azure CLI authentication." };
        var report = new Option<string>("--report") { Description = "New local HTML review report." };
        var evidence = new Option<string>("--evidence") { Description = "New local JSON evidence file." };
        var baseline = new Option<string>("--baseline") { Description = "Earlier design YAML for the report or evidence." };
        var test = new Command("test", "Compare a design with saved JSON or read-only Azure GET responses.")
            { file, snapshot, azure, format, report, evidence, baseline, catalog, version };
        test.Validators.Add(result =>
        {
            if ((result.GetValue(snapshot) is null) == (result.GetValue(azure) is null))
                result.AddError("Choose exactly one of --snapshot or --azure.");
            if (result.GetValue(baseline) is not null && result.GetValue(report) is null && result.GetValue(evidence) is null)
                result.AddError("A baseline requires --report or --evidence.");
            if (result.GetValue(catalog) is not null && result.GetValue(report) is null)
                result.AddError("Catalog display names require --report.");
        });
        test.SetAction(parse => Test(parse.GetValue(file)!, parse.GetValue(snapshot), parse.GetValue(azure),
            parse.GetValue(format)!, output, azureTest, parse.GetValue(baseline), parse.GetValue(report), parse.GetValue(evidence),
            parse.GetValue(catalog), parse.GetValue(version)));
        var before = new Argument<string>("before");
        var after = new Argument<string>("after");
        var summary = CompareResultsCommand.Markdown();
        var diff = new Command("diff", "Review changes between two designs without collecting resources.")
            { before, after, report, evidence, summary };
        diff.Validators.Add(result =>
        {
            if (result.GetValue(report) is null && result.GetValue(evidence) is null && result.GetValue(summary) is null)
                result.AddError("Choose --report, --evidence or --markdown.");
        });
        diff.SetAction(parse => Diff(parse.GetValue(before)!, parse.GetValue(after)!, parse.GetValue(report),
            parse.GetValue(evidence), parse.GetValue(summary), output, error));
        var compare = CompareResultsCommand.Create(before, after, format, report, catalog, version, output, error);
        var history = CompareHistoryCommand.Create(format, report, output, error);
        var root = new RootCommand("InfraSpecKit") { init, skill, catalogs, validate, preflight, render, test, diff, compare, history };
        var parsed = root.Parse(args, new ParserConfiguration { ResponseFileTokenReplacer = null });
        if (parsed.Errors.Count != 0 || args.Length == 0 ||
            ((parsed.GetValue(version) is not null || parsed.GetValue(strict)) && parsed.GetValue(catalog) is null))
        {
            error.WriteLine("Usage: infraspeckit init [--output <directory>]");
            error.WriteLine("       infraspeckit skill install [--agent codex|claude|copilot] [--output <project>]");
            error.WriteLine("       infraspeckit catalog scaffold <file> --output <directory>");
            error.WriteLine("       infraspeckit catalog coverage <file> --catalog <path> [--catalog-version <version>] [--format text|json]");
            error.WriteLine("       infraspeckit catalog plan <file> --catalog <path> [--catalog-version <version>] [--format text|json]");
            error.WriteLine("       infraspeckit validate <file> [--catalog <path> [--catalog-version <version>] [--strict]] [--providers <path>] [--format text|json]");
            error.WriteLine("       infraspeckit preflight <file> [--snapshot <file.json> | --azure <bindings.local.json>] [--format text|json]");
            error.WriteLine("       infraspeckit render <file> --output <file> [--format xlsx|html|test-spec] [--catalog <path> [--catalog-version <version>] [--strict]] [--providers <path>] [--include-scope-ids] [--baseline <before.yaml>] [--json]");
            error.WriteLine("       infraspeckit test <file> (--snapshot <file.json> | --azure <bindings.local.json>) [--format text|json] [--report <file.html> [--catalog <path> [--catalog-version <version>]]] [--evidence <file.json>] [--baseline <before.yaml>]");
            error.WriteLine("       infraspeckit diff <before.yaml> <after.yaml> [--report <file.html>] [--evidence <file.json>] [--markdown <file.md>]");
            error.WriteLine("       infraspeckit compare-results <before.json> <after.json> --design <file.yaml> [--previous-design <file.yaml>] [--markdown <file.md>] [--before-snapshot <a.json> --after-snapshot <b.json> [--match-array-keys]] [--before-bindings <file.json> --after-bindings <file.json>] [--format text|json] [--report <file.html> [--catalog <path> [--catalog-version <version>]]]");
            error.WriteLine("       infraspeckit compare-history <runs.json> [--format text|json] [--report <file.html>] [--markdown <file.md>] [--match-array-keys]");
            if (parsed.CommandResult.Command == compare &&
                parsed.Tokens.Any(token => token.Value is "--before-snapshot" or "--after-snapshot" or "--match-array-keys"))
                error.WriteLine(CompareResultsCommand.ReplayUsage);
            return 2;
        }
        return parsed.Invoke(new InvocationConfiguration { Output = output, Error = error });
    }

    private static int Scaffold(string path, string directory, TextWriter output, TextWriter error)
    {
        try
        {
            var result = SpecificationValidator.ReadDesign(ReadUtf8(path), "design.yaml", out var design);
            if (!result.Valid)
            {
                foreach (var diagnostic in result.Diagnostics)
                {
                    string position = diagnostic.Line is null ? "" : $" ({diagnostic.Line},{diagnostic.Column})";
                    error.WriteLine($"{diagnostic.Code}{position}: {diagnostic.Message}");
                }
                return 1;
            }

            var files = CatalogScaffold.Create(design!);
            LocalFiles.SaveCatalogs(directory, files);
            output.WriteLine($"Created {files.Count} display catalog(s). Edit name.ja and use the directory with --catalog.");
            return 0;
        }
        catch (InvalidDataException)
        {
            error.WriteLine("Cannot represent this design in a catalog. Check type, API version and protected paths.");
            return 1;
        }
        catch (Exception)
        {
            error.WriteLine("Cannot read the local UTF-8 design or write catalogs. Use a new or empty local directory.");
            return 2;
        }
    }

    private static CatalogEditPlan ReadCatalogPlan(string path, string catalog, string? version)
    {
        try
        {
            return CatalogEditPlan.Create(ReadUtf8(path), ReadCatalogs(catalog, out _), version);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new("error", [], ["ISK001"]);
        }
        catch (Exception)
        {
            return new("error", [], ["ISK002"]);
        }
    }

    private static int WriteCatalogPlan(CatalogEditPlan plan, string format, TextWriter output, TextWriter error)
    {
        if (format == "json")
        {
            // Keep this projection independent of the coverage contract and internal enum values.
            var groups = plan.Groups.Select(group => new
            {
                group.Coverage.Provider,
                group.Coverage.ResourceType,
                group.Coverage.ApiVersion,
                group.Coverage.Status,
                group.Coverage.CatalogVersion,
                Edits = group.Edits.Select(edit => new
                {
                    edit.Path,
                    Kind = edit.Kind switch
                    {
                        DisplayEditKind.Add => "add",
                        DisplayEditKind.Update => "update",
                        DisplayEditKind.Review => "review",
                        _ => throw new InvalidOperationException()
                    }
                })
            });
            output.WriteLine(JsonSerializer.Serialize(new { plan.Status, groups, plan.ErrorCodes }, JsonSerializerOptions.Web));
            return plan.Status switch { "complete" => 0, "incomplete" => 1, _ => 2 };
        }

        if (plan.Status == "error")
        {
            error.WriteLine($"Cannot plan display edits ({string.Join(", ", plan.ErrorCodes)}). Check inputs with validate.");
            return 2;
        }

        foreach (var group in plan.Groups)
        {
            var info = group.Coverage;
            string target = $"{PlainText(info.Provider)} | {PlainText(info.ResourceType)} | API {PlainText(info.ApiVersion)}";
            if (info.CatalogVersion is null)
            {
                string reason = info.Status == "notFound" ? "type not registered" : "API version mismatch";
                output.WriteLine($"{target} | No matching catalog ({reason})");
                continue;
            }

            output.WriteLine($"{target} | catalog {PlainText(info.CatalogVersion)}");
            if (group.Edits.Count == 0)
                output.WriteLine("  No edits needed.");
            foreach (var edit in group.Edits)
                output.WriteLine($"  {edit.Kind.ToString().ToUpperInvariant(),-7} {PlainText(edit.Path)}");
        }
        return plan.Status == "complete" ? 0 : 1;
    }

    private static int Coverage(CatalogCoverage result, string format, TextWriter output)
    {
        if (format == "json")
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
        else if (result.Status == "error")
            output.WriteLine($"Cannot check display names ({string.Join(", ", result.ErrorCodes)}). Check inputs with validate.");
        else
        {
            foreach (var group in result.Groups)
            {
                string edition = group.CatalogVersion is null ? "" : $" {PlainText(group.CatalogVersion)}";
                output.WriteLine($"{PlainText(group.Provider)} | {PlainText(group.ResourceType)} | API {PlainText(group.ApiVersion)}" +
                    $" | {group.Status}{edition} | missing {group.MissingPaths.Count}/{group.TotalPaths}");
                foreach (string pointer in group.MissingPaths)
                    output.WriteLine($"  {PlainText(pointer)}");
            }
            output.WriteLine($"Display names: {result.Status}");
        }
        return result.Status switch { "complete" => 0, "incomplete" => 1, _ => 2 };
    }

    private static int Diff(string before, string after, string? report, string? evidence, string? markdown,
        TextWriter output, TextWriter error)
    {
        try
        {
            var design = ReviewPlan.Prepare(ReadUtf8(after), ReadUtf8(before));
            if (design is null)
            {
                error.WriteLine("Invalid design or ambiguous masked resource IDs.");
                return 2;
            }
            CheckOutputs(report, evidence);
            if (markdown is not null)
                CheckDestination(markdown, ".md");
            SaveReview(new("design", design, null), report, evidence);
            if (markdown is not null)
                Save(markdown, stream => DesignSummary.Write(design.Changes!, stream));
            output.WriteLine($"Design differences: {design.Changes!.Count}");
            return 0;
        }
        catch (Exception)
        {
            error.WriteLine("Cannot read designs or create review. Use local inputs and new .html, .json or .md destinations.");
            return 2;
        }
    }

    private static int Test(string file, string? snapshot, string? azure, string format, TextWriter output,
        Func<string, string, Task<ComparisonResult>> azureTest, string? baseline, string? report, string? evidence,
        string? catalog, string? version)
    {
        ComparisonResult result;
        ReviewPlan? design = null;
        try
        {
            string source = snapshot ?? azure!;
            string yaml = ReadUtf8(file);
            if (report is not null || evidence is not null)
            {
                design = ReviewPlan.Prepare(yaml, baseline is null ? null : ReadUtf8(baseline),
                    catalog is null ? null : ReadCatalogs(catalog, out _), version);
                if (design is null)
                    return WriteResult(ComparisonResult.Error("invalidReviewDesign"), format, output);
                try { CheckOutputs(report, evidence); }
                catch (Exception) { return WriteResult(ComparisonResult.Error("reportFailed"), format, output); }
            }
            string data = ReadUtf8(source);
            result = azure is null ? OfflineTest.Run(yaml, data) : azureTest(yaml, data).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            result = ComparisonResult.Error("inputReadFailed");
        }
        catch (Exception)
        {
            result = ComparisonResult.Error("comparisonFailed");
        }

        if (design is not null)
        {
            try { SaveReview(new(azure is null ? "snapshot" : "azure", design, result), report, evidence); }
            catch (Exception) { result = ComparisonResult.Error("reportFailed"); }
        }
        return WriteResult(result, format, output);
    }

    private static int WriteResult(ComparisonResult result, string format, TextWriter output)
    {
        if (format == "json")
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
        else
        {
            foreach (var check in result.Checks)
            {
                string assertion = check.AssertionId is null ? "" : $" [{PlainText(check.AssertionId)}]";
                string path = check.Path.Length == 0 ? "" : $" {PlainText(check.Path)}";
                output.WriteLine($"{check.Status} {PlainText(check.ResourceId ?? "-")}{assertion}{path} {check.Reason}");
            }
            var counts = result.Summary;
            output.WriteLine($"Result {result.Status} | PASS {counts.Pass} FAIL {counts.Fail} ERROR {counts.Error} SKIP {counts.Skip}");
        }
        return result.Status switch { CheckStatus.PASS => 0, CheckStatus.ERROR => 2, _ => 1 };
    }

    private static int Validate(string path, string format, string? catalog, string? version, bool strict,
        TextWriter output, string? providers, string? destination = null, bool includeScopeIds = false,
        string kind = "xlsx", string? baseline = null)
    {
        string file = Path.GetFileName(path);
        string reading = file;
        string? previous = null;
        string yaml;
        List<CatalogSource>? sources = null;
        List<ProviderSource>? displays = null;
        try
        {
            yaml = ReadUtf8(path);
            if (baseline is not null)
            {
                reading = "baseline.yaml";
                previous = ReadUtf8(baseline);
            }
            if (catalog is not null)
                sources = ReadCatalogs(catalog, out reading);
            if (providers is not null)
            {
                displays = [];
                reading = Path.GetFileName(Path.TrimEndingDirectorySeparator(providers));
                foreach (var input in DefinitionFiles(providers))
                {
                    reading = Path.GetFileName(input);
                    displays.Add(new(reading, ReadUtf8(input)));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Write(new([new("ISK001", reading, "Cannot read local UTF-8 input.")]), file, format, output);
            return 2;
        }

        ValidationResult result;
        Design? design = null;
        try
        {
            result = destination is null
                ? SpecificationValidator.Validate(yaml, file, sources, version, strict, displays)
                : SpecificationValidator.ReadDesign(yaml, file, out design, sources, version, strict, displays, includeScopeIds, previous);
        }
        catch (Exception)
        {
            // Do not disclose exception details or input values in either output format.
            Write(new([new("ISK002", file, "Unexpected validation error.")]), file, format, output);
            return 2;
        }

        if (result.Valid && destination is not null)
        {
            try
            {
                SaveReport(design!, destination, kind);
            }
            catch (Exception)
            {
                Write(new([new("ISK003", Path.GetFileName(destination),
                    kind == "xlsx" ? "Cannot create workbook. Use a new local .xlsx path and check Excel limits."
                    : "Cannot create report. Use a new local .html path.")]), file, format, output);
                return 2;
            }
        }
        Write(result, file, format, output);
        if (result.Valid && destination is not null && format == "text")
            output.WriteLine($"Created {PlainText(Path.GetFileName(destination))}");
        return result.Valid ? 0 : 1;
    }

    private static void SaveReport(Design design, string destination, string kind)
    {
        CheckDestination(destination, kind == "xlsx" ? ".xlsx" : ".html");
        Save(destination, stream =>
        {
            if (kind == "xlsx")
                ExcelRenderer.Write(design, stream);
            else
                HtmlRenderer.Write(design, stream, testSpec: kind == "test-spec");
        });
    }

    private static void CheckOutputs(string? report, string? evidence)
    {
        if (report is not null)
            CheckDestination(report, ".html");
        if (evidence is not null)
            CheckDestination(evidence, ".json");
    }

    private static void SaveReview(ReviewDocument review, string? report, string? evidence)
    {
        if (report is not null)
            Save(report, stream => ReviewRenderer.Write(review, stream));
        if (evidence is not null)
            Save(evidence, stream => JsonSerializer.Serialize(stream, review, JsonSerializerOptions.Web));
    }

    private static void Write(ValidationResult result, string file, string format, TextWriter output)
    {
        if (format == "json")
        {
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
            return;
        }

        if (result.Valid)
            output.WriteLine($"{PlainText(file)}: valid");
        foreach (var match in result.Catalogs ?? [])
        {
            string source = match.File is null ? "" : $" {PlainText(match.File)} ({PlainText(match.CatalogVersion!)})";
            output.WriteLine($"{match.Path}: catalog {match.Status}{source} [{result.CatalogMode}]");
            foreach (string path in match.UnregisteredPaths)
                output.WriteLine($"  Unregistered: {PlainText(path)}");
        }
        foreach (var d in result.Diagnostics)
        {
            string position = d.Line is null ? "" : $"({d.Line},{d.Column})";
            string hint = d.Suggestion ?? (d.Code == "ISK204" ? $"Expected {d.Expected}." : "");
            output.WriteLine($"{PlainText(d.File)}{position}: {d.Code} {PlainText(d.Path)} {d.Message} {hint}".TrimEnd());
        }
    }

    internal static string PlainText(string value) =>
        new(value.Select(c => char.IsControl(c) ? '?' : c).ToArray());
}
