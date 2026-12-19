using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli.Azure;

internal static partial class ArmBindings
{
    internal static void Check(IReadOnlyList<ResourceTest> tests, string json, List<PreflightDiagnostic> diagnostics)
    {
        using var document = StrictJson.TryParse(json, out bool duplicateKeys);
        if (document is null)
            diagnostics.Add(new(duplicateKeys ? "duplicateKey" : "invalidJson"));
        else
            Bind(tests, document.RootElement, diagnostics);
    }

    // Bind all resources before requesting credentials. Never accept a host or a query from input.
    internal static Uri[]? Resolve(IReadOnlyList<ResourceTest> tests, string json)
    {
        using var document = StrictJson.Parse(json);
        return Bind(tests, document.RootElement, []);
    }

    private static Uri[]? Bind(IReadOnlyList<ResourceTest> tests, JsonElement root, List<PreflightDiagnostic> diagnostics)
    {
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1 ||
            !root.TryGetProperty("resources", out var entries) || entries.ValueKind != JsonValueKind.Object)
        {
            diagnostics.Add(new("invalidBindings"));
            return null;
        }

        var bindings = entries.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
        var requests = new Uri[tests.Count];
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var subscriptions = new Dictionary<string, Guid>(StringComparer.Ordinal);
        for (int i = 0; i < tests.Count; i++)
        {
            var test = tests[i];
            bindings.Remove(test.Id, out var entry);
            string? problem = CheckEntry(test, entry, ids, subscriptions, out var endpoint);
            if (problem is not null)
                diagnostics.Add(new(problem, $"/resources/{i}"));
            else
                requests[i] = endpoint!;
        }
        if (bindings.Count > 0)
            diagnostics.Add(new("unexpectedBinding"));

        // Never return a partial request plan, even if only the final entry failed.
        return diagnostics.Count == 0 ? requests : null;
    }

    private static string? CheckEntry(ResourceTest test, JsonElement entry, HashSet<string> ids,
        Dictionary<string, Guid> subscriptions, out Uri? endpoint)
    {
        endpoint = null;
        if (test.Provider != "azure")
            return "unsupportedProvider";
        if (test.Id.Contains("/subscriptions/", StringComparison.OrdinalIgnoreCase))
            return "invalidLogicalId";
        if (entry.ValueKind == JsonValueKind.Undefined)
            return "missingBinding";
        if (entry.ValueKind != JsonValueKind.Object || entry.EnumerateObject().Count() != 2 ||
            !entry.TryGetProperty("resourceId", out var resourceId) || resourceId.ValueKind != JsonValueKind.String ||
            !entry.TryGetProperty("apiVersion", out var version) || version.ValueKind != JsonValueKind.String)
            return "invalidBinding";
        if (!ValidVersion(test.ApiVersion))
            return "invalidApiVersion";
        if (version.GetString() != test.ApiVersion)
            return "apiVersionMismatch";

        string id = resourceId.GetString()!;
        var match = ResourceId().Match(id);
        if (!match.Success)
            return "invalidResourceId";
        if (!ids.Add(id))
            return "duplicateResourceId";
        if (SensitiveType().IsMatch(test.Type))
            return "restrictedType";
        if (!Same(test.Type, match.Groups["type"].Value))
            return "resourceTypeMismatch";
        if (!Same(test.Name, match.Groups["name"].Value))
            return "nameMismatch";
        if (!Same(test.ScopeValue("resourceGroup"), match.Groups["group"].Value))
            return "resourceGroupMismatch";

        var subscription = Guid.Parse(match.Groups["subscription"].Value);
        string expected = test.ScopeValue("subscriptionId")!;
        if (subscription == Guid.Empty)
            return "invalidSubscription";
        if (Placeholder().IsMatch(expected))
        {
            // A placeholder is bound only by the local file, never by environment expansion.
            if (!subscriptions.TryAdd(expected, subscription) && subscriptions[expected] != subscription)
                return "placeholderConflict";
        }
        else if (!Guid.TryParseExact(expected, "D", out var configured) || configured != subscription)
            return "subscriptionMismatch";

        return Uri.TryCreate($"https://management.azure.com{id}?api-version={test.ApiVersion}", UriKind.Absolute,
            out endpoint) ? null : "invalidResourceId";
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
