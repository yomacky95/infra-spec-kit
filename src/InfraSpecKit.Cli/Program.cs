using System.CommandLine;
using System.Text;
using System.Text.Json;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli;

public static class Program
{
    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        var file = new Argument<string>("file");
        var format = new Option<string>("--format") { DefaultValueFactory = _ => "text" };
        format.AcceptOnlyFromAmong(StringComparer.Ordinal, "text", "json");
        var validate = new Command("validate", "Validate a local YAML specification.") { file, format };
        validate.SetAction(parse => Validate(parse.GetValue(file)!, parse.GetValue(format)!, output));
        var root = new RootCommand("InfraSpecKit") { validate };
        var parsed = root.Parse(args, new ParserConfiguration { ResponseFileTokenReplacer = null });
        if (parsed.Errors.Count != 0 || args.Length == 0)
        {
            error.WriteLine("Usage: infraspeckit validate <file> [--format text|json]");
            return 2;
        }
        return parsed.Invoke(new InvocationConfiguration { Output = output, Error = error });
    }

    private static int Validate(string path, string format, TextWriter output)
    {
        string file = Path.GetFileName(path);
        string yaml;
        try
        {
            var bytes = File.ReadAllBytes(path);
            var utf8 = new UTF8Encoding(false, true);
            var bom = Encoding.UTF8.Preamble;
            yaml = utf8.GetString(bytes.AsSpan().StartsWith(bom) ? bytes.AsSpan(bom.Length) : bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Write(new([new("ISK001", file, "Cannot read file as UTF-8.")]), file, format, output);
            return 2;
        }

        ValidationResult result;
        try
        {
            result = SpecificationValidator.Validate(yaml, file);
        }
        catch (Exception)
        {
            // Do not disclose exception details or input values in either output format.
            Write(new([new("ISK002", file, "Unexpected validation error.")]), file, format, output);
            return 2;
        }

        Write(result, file, format, output);
        return result.Valid ? 0 : 1;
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
        foreach (var d in result.Diagnostics)
        {
            string position = d.Line is null ? "" : $"({d.Line},{d.Column})";
            string hint = d.Suggestion ?? (d.Code == "ISK204" ? $"Expected {d.Expected}." : "");
            output.WriteLine($"{PlainText(file)}{position}: {d.Code} {PlainText(d.Path)} {d.Message} {hint}".TrimEnd());
        }
    }

    private static string PlainText(string value) =>
        new(value.Select(c => char.IsControl(c) ? '?' : c).ToArray());
}
