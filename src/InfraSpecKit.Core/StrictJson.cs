using System.Text.Json;

namespace InfraSpecKit.Core;

public static class StrictJson
{
    internal static string TypeName(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True or JsonValueKind.False => "boolean",
        _ => value.ValueKind.ToString().ToLowerInvariant()
    };

    public static JsonDocument Parse(string text)
    {
        var document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
        try
        {
            CheckUnicode(document.RootElement);
            return document;
        }
        catch
        {
            document.Dispose();
            throw;
        }
    }

    // JsonDocument defers decoding strings. Invalid surrogate escapes must fail even in unused data.
    private static void CheckUnicode(JsonElement value)
    {
        try
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    _ = value.GetString();
                    break;
                case JsonValueKind.Array:
                    foreach (var item in value.EnumerateArray())
                        CheckUnicode(item);
                    break;
                case JsonValueKind.Object:
                    foreach (var field in value.EnumerateObject())
                    {
                        _ = field.Name;
                        CheckUnicode(field.Value);
                    }
                    break;
            }
        }
        catch (InvalidOperationException)
        {
            throw new JsonException();
        }
    }
}
