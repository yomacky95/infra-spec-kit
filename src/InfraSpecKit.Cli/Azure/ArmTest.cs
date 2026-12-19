using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using InfraSpecKit.Core;

namespace InfraSpecKit.Cli.Azure;

internal static class ArmTest
{
    internal static HttpClientHandler CreateHandler() => new() { AllowAutoRedirect = false, UseCookies = false };

    internal static async Task<ComparisonResult> RunAsync(string yaml, string bindings,
        TokenCredential? credential = null, HttpMessageHandler? handler = null)
    {
        var tests = ResourceTest.Prepare(yaml);
        if (tests is null)
            return ComparisonResult.Error("invalidDesign");

        Uri[]? requests;
        try
        {
            requests = ArmBindings.Resolve(tests, bindings);
        }
        catch (JsonException)
        {
            return ComparisonResult.Error("invalidBindings");
        }
        if (requests is null)
            return ComparisonResult.Error("invalidBindings");

        AccessToken token;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            credential ??= new AzureCliCredential();
            token = await credential.GetTokenAsync(
                new TokenRequestContext(["https://management.azure.com/.default"]), timeout.Token).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Azure CLI diagnostics can contain tenant, account and credential information.
            return ComparisonResult.Error("authenticationFailed");
        }

        using var client = new HttpClient(handler ?? CreateHandler())
        {
            Timeout = TimeSpan.FromSeconds(30),
            MaxResponseContentBufferSize = 8 * 1024 * 1024
        };
        var results = new List<ComparisonResult>();
        for (int i = 0; i < tests.Count; i++)
            results.Add(await ReadAsync(client, requests[i], token, tests[i]).ConfigureAwait(false));
        return ComparisonResult.Combine(results);
    }

    private static async Task<ComparisonResult> ReadAsync(HttpClient client, Uri endpoint, AccessToken token, ResourceTest test)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
                return test.Error(response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "accessDenied",
                    HttpStatusCode.NotFound => "resourceNotFound",
                    HttpStatusCode.TooManyRequests => "throttled",
                    _ => "collectionFailed"
                });

            var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            using var json = StrictJson.Parse(new UTF8Encoding(false, true).GetString(bytes));
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.TryGetProperty("error", out _) ||
                (root.TryGetProperty("id", out var id) && (id.ValueKind != JsonValueKind.String ||
                    !endpoint.AbsolutePath.Equals(id.GetString(), StringComparison.OrdinalIgnoreCase))))
                return test.Error("invalidResponse");

            return test.Compare(root);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
        {
            return test.Error("invalidResponse");
        }
        catch (OperationCanceledException)
        {
            return test.Error("collectionTimeout");
        }
        catch (Exception)
        {
            // Transport exceptions may contain the full request URI. Do not put them in diagnostics.
            return test.Error("collectionFailed");
        }
    }
}
