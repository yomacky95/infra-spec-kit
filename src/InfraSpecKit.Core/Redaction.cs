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

    public static string Text(string text) => IsSensitive(text) ? Mask : text;

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;

    [GeneratedRegex(@"password|passwd|passphrase|secret|token|credential|connectionstring|privatekey|sharedkey|accesskey|accountkey|apikey|signingkey|primarykey|secondarykey|authorization|sasuri|sasurl|sharedaccesssignature|^(pwd|key|keys|sas|sig|signature)$|パスワード|秘密鍵|トークン|シークレット", Options)]
    private static partial Regex SensitiveKey();

    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----|\bbearer\s+\S+|(?:password|pwd|secret|accountkey|accesskey|api[_-]?key|token|sharedaccesssignature|[?&]sig)\s*[:=]\s*\S+|://[^/\s:]+:[^/\s]+@|\b(?:github_pat_|gh[pousr]_|eyJ[\w-]+\.)", Options)]
    private static partial Regex SensitiveText();
}
