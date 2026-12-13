using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace InfraSpecKit.Core;

public static class CatalogScaffold
{
    private static readonly JsonSerializerOptions Strings = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    // Use only paths from the protected report model. Never serialize a resource or a parameter.
    public static IReadOnlyList<CatalogSource> Create(Design design)
    {
        var groups = design.Resources
            .GroupBy(r => new CatalogKey(r.Target?.Provider ?? design.Provider, r.Type, r.ApiVersion))
            .OrderBy(g => g.Key.Provider, StringComparer.Ordinal)
            .ThenBy(g => g.Key.ResourceType, StringComparer.Ordinal)
            .ThenBy(g => g.Key.ApiVersion, StringComparer.Ordinal);
        var files = new List<CatalogSource>();
        foreach (var group in groups)
        {
            var key = group.Key;
            var yaml = new StringBuilder();
            yaml.Append("formatVersion: \"1.1\"\ncatalogVersion: \"draft\"\n")
                .Append("provider: ").Append(Quote(key.Provider)).Append('\n')
                .Append("resourceType: ").Append(Quote(key.ResourceType)).Append('\n')
                .Append("apiVersion: ").Append(Quote(key.ApiVersion)).Append("\ndisplay:\n");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var parameter in group.SelectMany(r => r.Parameters))
            {
                if (!seen.Add(parameter.Path))
                    continue;
                string path = Quote(parameter.Path);
                yaml.Append("  - path: ").Append(path).Append("\n    name: {ja: ").Append(path).Append("}\n");
            }

            var source = new CatalogSource(FileName(files.Count + 1, key.ResourceType), yaml.ToString());
            // Specification type and API version fields permit a wider set of strings than catalog tokens.
            var errors = new List<Diagnostic>();
            if (Catalog.Read(source, errors) is null || errors.Count != 0)
                throw new InvalidDataException();
            files.Add(source);
        }
        return files;
    }

    private static string FileName(int index, string type)
    {
        // A numeric prefix also distinguishes identical suffixes on case-insensitive file systems.
        string suffix = type[(type.LastIndexOf('/') + 1)..];
        string label = new(suffix.Where(char.IsAsciiLetterOrDigit).Take(40).ToArray());
        return FormattableString.Invariant($"{index:D3}-{(label.Length == 0 ? "resource" : label)}.catalog.yaml");
    }

    private static string Quote(string text)
    {
        // Check credentials even when a URL's slashes have been escaped in a JSON Pointer.
        if (text == Redaction.Mask || Redaction.IsSensitive(text.Replace("~1", "/").Replace("~0", "~")))
            throw new InvalidDataException();
        return JsonSerializer.Serialize(text, Strings);
    }
}
