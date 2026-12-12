using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli.Azure;

internal static partial class ArmBindings
{
    // Bind all resources before requesting credentials. Never accept a host or a query from input.
    internal static Uri[]? Resolve(IReadOnlyList<ResourceTest> tests, string json)
    {
        using var document = StrictJson.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1 ||
            !root.TryGetProperty("resources", out var entries) || entries.ValueKind != JsonValueKind.Object ||
            entries.EnumerateObject().Count() != tests.Count)
            return null;

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var subscriptions = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var requests = new List<Uri>();
        foreach (var test in tests)
        {
            if (test.Provider != "azure" || test.Id.Contains("/subscriptions/", StringComparison.OrdinalIgnoreCase) ||
                !entries.TryGetProperty(test.Id, out var entry) ||
                entry.ValueKind != JsonValueKind.Object || entry.EnumerateObject().Count() != 2 ||
                !entry.TryGetProperty("resourceId", out var resourceId) || resourceId.ValueKind != JsonValueKind.String ||
                !entry.TryGetProperty("apiVersion", out var version) || version.ValueKind != JsonValueKind.String ||
                version.GetString() != test.ApiVersion || !ValidVersion(test.ApiVersion))
                return null;

            string id = resourceId.GetString()!;
            var match = ResourceId().Match(id);
            if (!match.Success || !ids.Add(id) || !Same(test.Name, match.Groups["name"].Value) ||
                !Same(test.Type, match.Groups["type"].Value) || !Same(test.ScopeValue("resourceGroup"), match.Groups["group"].Value) ||
                SensitiveType().IsMatch(test.Type))
                return null;

            var subscription = Guid.Parse(match.Groups["subscription"].Value);
            string expected = test.ScopeValue("subscriptionId")!;
            if (subscription == Guid.Empty)
                return null;
            if (Placeholder().IsMatch(expected))
            {
                // A placeholder is bound only by the local file, never by environment expansion.
                if (!subscriptions.TryAdd(expected, subscription) && subscriptions[expected] != subscription)
                    return null;
            }
            else if (!Guid.TryParseExact(expected, "D", out var configured) || configured != subscription)
                return null;

            requests.Add(new Uri($"https://management.azure.com{id}?api-version={test.ApiVersion}"));
        }
        return requests.ToArray();
    }

    private static bool Same(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool ValidVersion(string value)
    {
        const string preview = "-preview";
        string date = value.EndsWith(preview, StringComparison.Ordinal) ? value[..^preview.Length] : value;
        return date.Length == 10 && DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    // Only direct resource-group resources. No children, actions, encoded delimiters or dot segments.
    [GeneratedRegex(@"\A/subscriptions/(?<subscription>[a-fA-F0-9]{8}(?:-[a-fA-F0-9]{4}){3}-[a-fA-F0-9]{12})/resourceGroups/(?<group>[a-zA-Z0-9_-][a-zA-Z0-9_.()-]*)/providers/(?<type>Microsoft\.[a-zA-Z0-9]+/[a-zA-Z][a-zA-Z0-9]*)/(?<name>[a-zA-Z0-9_-][a-zA-Z0-9_.()-]*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ResourceId();

    [GeneratedRegex(@"secret|credential|password|token|connectionstring|/keys?$|/list|accesskey|privatekey|publishingprofile", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveType();

    [GeneratedRegex(@"\A\$\{[A-Za-z_][A-Za-z0-9_]*\}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
