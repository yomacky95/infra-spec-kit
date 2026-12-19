using System.CommandLine;
using System.Text.Json;
using InfraSpecKit.Cli.Azure;
using InfraSpecKit.Core;
using static InfraSpecKit.Cli.LocalFiles;

namespace InfraSpecKit.Cli;

internal static class PreflightCommand
{
    internal static Command Create(Argument<string> file, Option<string> snapshot, Option<string> format, TextWriter output)
    {
        var bindings = new Option<string>("--azure") { Description = "Check a local Azure mapping without authentication or HTTP requests." };
        var preflight = new Command("preflight", "Check the design, assertion paths and optional input mapping offline without comparing values.")
            { file, snapshot, bindings, format };
        preflight.Validators.Add(result =>
        {
            if (result.GetValue(snapshot) is not null && result.GetValue(bindings) is not null)
                result.AddError("Choose at most one of --snapshot or --azure.");
        });
        preflight.SetAction(parse => Run(parse.GetValue(file)!, parse.GetValue(snapshot),
            parse.GetValue(bindings), parse.GetValue(format)!, output));
        return preflight;
    }

    private static PreflightResult CheckAzure(string yaml, string json)
    {
        var design = PreflightResult.CheckDesign(yaml, out var resources);
        if (resources is null)
            return design;

        var diagnostics = design.Diagnostics.ToList();
        ArmBindings.Check(resources, json, diagnostics);
        return design with { Status = diagnostics.Count == 0 ? "ready" : "invalid", Diagnostics = diagnostics };
    }

    private static int Run(string file, string? snapshot, string? bindings, string format, TextWriter output)
    {
        PreflightResult result;
        bool reading = true;
        try
        {
            string yaml = ReadUtf8(file);
            string? source = bindings ?? snapshot;
            string? data = source is null ? null : ReadUtf8(source);
            reading = false;
            result = bindings is null ? PreflightResult.Check(yaml, data) : CheckAzure(yaml, data!);
        }
        catch (Exception)
        {
            result = new("error", 0, [new(reading ? "ISK001" : "ISK002")])
            { Scope = snapshot is null ? "design" : "snapshot" };
        }

        if (bindings is not null)
            result = result with { Scope = "azure", NotChecked = ["resourceExistence", "permissions", "getResponseSafety"] };

        if (format == "json")
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
        else
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                string location = diagnostic.Line is null ? "" : $" ({diagnostic.Line},{diagnostic.Column})";
                string detail = diagnostic.Code switch
                {
                    "invalidOrUnsupportedPath" => $"{diagnostic.Path} Use a supported exists JSONPath.",
                    "invalidJson" when bindings is not null => "Check the JSON syntax and Unicode in the Azure mapping.",
                    "duplicateKey" when bindings is not null => "Remove duplicate JSON keys from the Azure mapping.",
                    "invalidJson" => "Check the JSON syntax and Unicode in the snapshot.",
                    "duplicateKey" => "Remove duplicate JSON keys from the snapshot.",
                    "invalidBindings" => "Use a single resources object in the Azure mapping.",
                    "unexpectedBinding" => "The Azure mapping contains an ID not in the design.",
                    "unsupportedProvider" => $"{diagnostic.Path} Expected an Azure resource.",
                    "invalidLogicalId" => $"{diagnostic.Path} Use a logical ID instead of an ARM ID.",
                    "missingBinding" => $"{diagnostic.Path} Missing from the Azure mapping.",
                    "invalidBinding" => $"{diagnostic.Path} Supply only resourceId and apiVersion as strings.",
                    "invalidApiVersion" => $"{diagnostic.Path} Use a valid YYYY-MM-DD or YYYY-MM-DD-preview version.",
                    "apiVersionMismatch" => $"{diagnostic.Path} API versions differ.",
                    "invalidResourceId" => $"{diagnostic.Path} Expected a direct resource group resource ID.",
                    "duplicateResourceId" => $"{diagnostic.Path} ARM ID already assigned.",
                    "restrictedType" => $"{diagnostic.Path} Resource type is blocked.",
                    "resourceTypeMismatch" => $"{diagnostic.Path} Resource types differ.",
                    "nameMismatch" => $"{diagnostic.Path} Resource names differ.",
                    "resourceGroupMismatch" => $"{diagnostic.Path} Check the resource group.",
                    "invalidSubscription" => $"{diagnostic.Path} A nonzero subscription ID is required.",
                    "subscriptionMismatch" => $"{diagnostic.Path} Check the subscription ID.",
                    "placeholderConflict" => $"{diagnostic.Path} One placeholder maps to multiple subscriptions.",
                    "invalidSnapshot" => "Use a resources object and optional skipped array only.",
                    "invalidSkipped" => "Use an array of logical IDs for skipped.",
                    "unexpectedResource" => "The snapshot contains an ID not in the design.",
                    "unknownSkipped" => "The skipped list contains an ID not in the design.",
                    "duplicateSkipped" => $"Remove repeated IDs from skipped. {diagnostic.Path}".TrimEnd(),
                    "conflictingSkipped" => $"{diagnostic.Path} Found in both resources and skipped.",
                    "missingResource" => $"{diagnostic.Path} Missing from resources and skipped.",
                    "invalidResource" => $"{diagnostic.Path} Expected a response object.",
                    "excluded" => $"{diagnostic.Path} Explicitly excluded from the test.",
                    "ISK201" => $"{diagnostic.Path} Required property is missing.",
                    "ISK001" when bindings is not null => "Cannot read the local UTF-8 design or Azure mapping.",
                    "ISK001" when snapshot is not null => "Cannot read the local UTF-8 design or snapshot.",
                    "ISK001" => "Cannot read the local UTF-8 design.",
                    "ISK002" => "Cannot complete the design check.",
                    _ => "Check the design with validate."
                };
                output.WriteLine($"{diagnostic.Code}{location}: {detail}");
            }
            output.WriteLine($"Preflight ({result.Scope}): {result.Status} | Assertion paths checked: {result.AssertionsChecked} | Test not run.");
            if (bindings is not null)
                output.WriteLine("Offline only. Resource existence, permissions and GET response safety were not checked.");
        }
        return result.Status switch { "ready" => 0, "invalid" or "incomplete" => 1, _ => 2 };
    }
}
