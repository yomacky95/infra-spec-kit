using System.Text.Json;
using System.Text.RegularExpressions;

namespace InfraSpecKit.Core;

internal static partial class Redaction
{
    public const string Mask = "[MASKED]";

    public static bool Key(string key)
    {
        string normalized = new(key.Where(char.IsLetterOrDigit).ToArray());
        return SensitiveKey().IsMatch(normalized);
    }

    public static bool IsSensitive(string text) => SensitiveText().IsMatch(text);

    // An escaped JSON Pointer can hide the slashes of a URL containing credentials.
    public static bool IsProtectedIdentifier(string text) =>
        text == Mask || IsSensitive(text.Replace("~1", "/").Replace("~0", "~"));

    public static bool HideChildren(JsonElement parent, string key) =>
        Key(key) || (key.Equals("value", StringComparison.OrdinalIgnoreCase) &&
            parent.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String && Key(name.GetString()!));

    public static string AssertionPath(string path) =>
        path.Split(['.', '[', ']', '\'', '"'], StringSplitOptions.RemoveEmptyEntries).Any(Key) ? Mask : Text(path);

    // Preserve JSON Pointer syntax without disclosing child names below a protected field.
    public static string Pointer(string path, Func<string, bool>? marked = null)
    {
        if (IsSensitive(path))
            return "/" + Mask;
        for (int start = 1; start < path.Length;)
        {
            int end = path.IndexOf('/', start);
            if (end < 0)
                break;
            if (Key(path[start..end]) || marked?.Invoke(path[..end]) == true)
                return path[..end];
            start = end + 1;
        }
        return path;
    }

    public static string Text(string text) => IsSensitive(text) ? Mask : text;

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;

    [GeneratedRegex(@"password|passwd|passphrase|secret|token|credential|connectionstring|privatekey|sharedkey|accesskey|accountkey|apikey|signingkey|primarykey|secondarykey|authorization|sasuri|sasurl|sharedaccesssignature|^(pwd|key|keys|sas|sig|signature)$|パスワード|秘密鍵|トークン|シークレット", Options)]
    private static partial Regex SensitiveKey();

    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----|\bbearer\s+\S+|(?:password|pwd|secret|accountkey|accesskey|api[_-]?key|token|sharedaccesssignature|[?&]sig)\s*[:=]\s*\S+|://[^/\s:]+:[^/\s]+@|\b(?:github_pat_|gh[pousr]_|eyJ[\w-]+\.)", Options)]
    private static partial Regex SensitiveText();
}
