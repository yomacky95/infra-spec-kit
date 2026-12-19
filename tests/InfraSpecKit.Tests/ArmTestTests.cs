using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;
using InfraSpecKit.Cli;
using InfraSpecKit.Cli.Azure;
using InfraSpecKit.Cli.Html;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ArmTestTests
{
    private const string Subscription = "11111111-1111-1111-1111-111111111111";
    private const string Prefix = "/subscriptions/" + Subscription + "/resourceGroups/rg-sample-prod/providers/";
    private const string StorageId = Prefix + "Microsoft.Storage/storageAccounts/stsampleprod001";
    private const string NetworkId = Prefix + "Microsoft.Network/virtualNetworks/vnet-sample";
    private const string Version = "2025-08-01";
    private const string Bad = "hidden-detail";
    private static string Sample(string file) => Path.Combine(AppContext.BaseDirectory, "samples", file);
    private static string Storage => File.ReadAllText(Sample("storage.yaml"));
    private static string Snapshot => File.ReadAllText(Sample("offline/storage.json"));
    private static string Response => JsonSerializer.Deserialize<JsonElement>(Snapshot)
        .GetProperty("resources").GetProperty("storage-main").GetRawText();

    private static string Bind(string id = StorageId, string version = Version) =>
        JsonSerializer.Serialize(new
        {
            resources = new Dictionary<string, object>
            {
                ["storage-main"] = new { resourceId = id, apiVersion = version }
            }
        });

    private sealed class FakeCredential(bool fail = false) : TokenCredential
    {
        public List<string> Scopes { get; } = [];

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            Scopes.AddRange(requestContext.Scopes);
            if (fail)
                throw new InvalidOperationException(Bad);
            return ValueTask.FromResult(new AccessToken(Bad, DateTimeOffset.UtcNow.AddMinutes(5)));
        }
    }

    private sealed class FakeHandler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(HttpMethod Method, string Url, string? Authorization, bool HasBody)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.Method, request.RequestUri!.AbsoluteUri,
                request.Headers.Authorization?.ToString(), request.Content is not null));
            return Task.FromResult(respond(Requests.Count));
        }
    }

    private static HttpResponseMessage Ok(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static void CheckSchema(string name, string json)
    {
        var schema = TestSchemas.Load(name);
        Assert.True(schema.Evaluate(JsonSerializer.Deserialize<JsonElement>(json)).IsValid);
    }

    [Fact]
    public async Task ResultAndEvidenceResolveStatusLocallyForBothSources()
    {
        using var handler = new FakeHandler(_ => Ok(Response));
        var arm = await ArmTest.RunAsync(Storage, Bind(), new FakeCredential(), handler);
        var offline = OfflineTest.Run(Storage, Snapshot);
        var design = ReviewPlan.Prepare(Storage, null);
        Assert.NotNull(design);
        var resultSchema = TestSchemas.Load("test-result");
        var evidenceSchema = TestSchemas.Load("evidence");
        Assert.Null(Json.Schema.SchemaRegistry.Global.Get(resultSchema.BaseUri));
        Assert.Null(Json.Schema.SchemaRegistry.Global.Get(evidenceSchema.BaseUri));

        foreach (var (source, comparison) in new[] { ("snapshot", offline), ("azure", arm) })
        {
            Assert.Equal(CheckStatus.PASS, comparison.Status);
            var document = new ReviewDocument(source, design, comparison);
            var evidence = JsonSerializer.SerializeToNode(document, JsonSerializerOptions.Web)!;
            var result = evidence["result"]!;
            void Check(bool valid)
            {
                Assert.Equal(valid, resultSchema.Evaluate(JsonSerializer.SerializeToElement(result)).IsValid);
                Assert.Equal(valid, evidenceSchema.Evaluate(JsonSerializer.SerializeToElement(evidence)).IsValid);
            }

            Check(true);
            result["status"] = "UNKNOWN";
            Check(false);
            result["status"] = "PASS";
            result["checks"]![0]!["status"] = "UNKNOWN";
            Check(false);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UsesOnlyExplicitGetAndMatchesOfflineOutput(bool changeDesign)
    {
        string yaml = changeDesign ? Storage.Replace("allowBlobPublicAccess: false", "allowBlobPublicAccess: true") : Storage;
        var auth = new FakeCredential();
        using var handler = new FakeHandler(_ => Ok(Response));
        CheckSchema("azure-bindings", Bind());
        var result = await ArmTest.RunAsync(yaml, Bind(), auth, handler);
        Assert.Equal(changeDesign ? new CheckSummary(7, 1, 0, 0) : new CheckSummary(8, 0, 0, 0), result.Summary);
        Assert.Equal(changeDesign ? CheckStatus.FAIL : CheckStatus.PASS, result.Status);
        Assert.Equal(OfflineTest.Run(yaml, Snapshot).Checks, result.Checks);
        if (changeDesign)
            Assert.Equal("/properties/allowBlobPublicAccess", Assert.Single(result.Checks, c => c.Reason == "valueMismatch").Path);
        Assert.Equal(["https://management.azure.com/.default"], auth.Scopes);
        Assert.Equal((HttpMethod.Get, $"https://management.azure.com{StorageId}?api-version={Version}",
            "Bearer " + Bad, false), Assert.Single(handler.Requests));
    }

    [Theory]
    [InlineData(null, "missingProperty", "notFound")]
    [InlineData("null", "match", "exists")]
    [InlineData("false", "typeMismatch", "exists")]
    [InlineData("0", "typeMismatch", "exists")]
    [InlineData("\"\"", "typeMismatch", "exists")]
    public async Task PresenceAndTypedChecksAgreeAcrossSources(string? field, string fieldReason, string assertionReason)
    {
        string yaml = $$"""
            version: "1.0"
            metadata: {project: Demo, environment: test}
            target: {provider: azure, subscriptionId: "{{Subscription}}", resourceGroup: rg-sample-prod}
            resources:
              - id: storage-main
                name: demo
                type: Microsoft.Fiction/widgets
                apiVersion: "{{Version}}"
                expected:
                  field: null
                  enabled: false
                  count: 0
                  label: ""
                  stages: [first, second]
                  password: {hidden-child: hidden-value}
                assertions: [{id: present, path: '$.field', operator: exists}]
            """;
        var observed = JsonNode.Parse("""
            {"enabled":0,"count":false,"label":null,"stages":["second","first"],
             "password":{"hidden-child":"hidden-observed"}}
            """)!.AsObject();
        if (field is not null)
            observed.Add("field", JsonNode.Parse(field));
        string response = observed.ToJsonString();
        using var handler = new FakeHandler(_ => Ok(response));
        var result = await ArmTest.RunAsync(yaml, Bind(Prefix + "Microsoft.Fiction/widgets/demo"), new FakeCredential(), handler);
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Requests).Method);
        var offline = OfflineTest.Run(yaml, new JsonObject { ["resources"] = new JsonObject { ["storage-main"] = observed } }.ToJsonString());
        Assert.Equal(offline.Checks, result.Checks);
        Assert.Equal(CheckStatus.FAIL, result.Status);
        Assert.Equal(["/field", "/enabled", "/count", "/label", "/stages/0", "/stages/1", "/password", "$.field"],
            result.Checks.Select(c => c.Path));
        Assert.Equal([fieldReason, "typeMismatch", "typeMismatch", "typeMismatch", "valueMismatch", "valueMismatch",
            "valueMismatch", assertionReason], result.Checks.Select(c => c.Reason));
        Assert.All(result.Checks, check => Assert.Equal(
            check.Reason is "match" or "exists" ? CheckStatus.PASS : CheckStatus.FAIL, check.Status));
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(result));
    }

    [Theory]
    [InlineData("""[{"id":"hidden-B"},{"id":"hidden-A"}]""", CheckStatus.PASS)]
    [InlineData("""[{"id":"hidden-B"}]""", CheckStatus.FAIL)]
    [InlineData("""[{"id":"hidden-B"},{"id":"hidden-B"}]""", CheckStatus.ERROR)]
    public async Task KeyedArraysMatchOfflineChecksForUnregisteredTypes(string items, CheckStatus status)
    {
        const string type = "Microsoft.Fiction/widgets";
        string yaml = $$"""
            version: "1.0"
            metadata: {project: Demo, environment: test}
            target: {provider: azure, subscriptionId: "{{Subscription}}", resourceGroup: rg-sample-prod}
            resources:
              - id: storage-main
                name: demo
                type: {{type}}
                apiVersion: "{{Version}}"
                arrayMatching: [{path: /items, key: id}]
                expected: {items: [{id: hidden-A}, {id: hidden-B}]}
            """;
        string bindings = Bind(Prefix + type + "/demo");
        string response = "{\"items\":" + items + "}";
        using var handler = new FakeHandler(_ => Ok(response));
        var result = await ArmTest.RunAsync(yaml, bindings, new FakeCredential(), handler);
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Requests).Method);
        Assert.Equal(status, result.Status);
        Assert.Equal(OfflineTest.Run(yaml, "{\"resources\":{\"storage-main\":" + response + "}}").Checks, result.Checks);
        Assert.DoesNotContain("hidden-", JsonSerializer.Serialize(result));
        await Rejected(yaml.Replace("hidden-B", "hidden-A"), bindings, "invalidDesign");
    }

    private const string Mixed = """
        version: "1.1"
        metadata: {project: Demo, environment: test}
        targets:
          - id: main
            name: example
            provider: azure
            scope: {subscriptionId: "11111111-1111-1111-1111-111111111111", resourceGroup: rg-sample-prod}
        resources:
          - id: storage-main
            name: stsampleprod001
            target: main
            type: Microsoft.Storage/storageAccounts
            apiVersion: "2025-08-01"
            expected: {location: japaneast}
          - id: network
            name: vnet-sample
            target: main
            type: Microsoft.Network/virtualNetworks
            apiVersion: "2026-03-01"
            expected: {properties: {addressSpace: {addressPrefixes: ["10.0.0.0/16"]}}}
        """;

    private static string Both => JsonSerializer.Serialize(new
    {
        resources = new Dictionary<string, object>
        {
            ["network"] = new { resourceId = NetworkId, apiVersion = "2026-03-01" },
            ["storage-main"] = new { resourceId = StorageId, apiVersion = Version }
        }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DifferentTypesUseDesignOrderAndContinueAfterFailure(bool fail)
    {
        using var handler = new FakeHandler(i => i == 1
            ? fail ? new HttpResponseMessage(HttpStatusCode.Forbidden) : Ok(Response)
            : Ok("""{"properties":{"addressSpace":{"addressPrefixes":["10.0.0.0/16"]}}}"""));
        var result = await ArmTest.RunAsync(Mixed, Both, new FakeCredential(), handler);
        Assert.Equal(fail ? CheckStatus.ERROR : CheckStatus.PASS, result.Status);
        Assert.Equal(["storage-main", "network"], result.Checks.Select(c => c.ResourceId));
        Assert.Equal(CheckStatus.PASS, result.Checks.Last().Status);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, r => Assert.Equal(HttpMethod.Get, r.Method));
        Assert.EndsWith(StorageId + "?api-version=2025-08-01", handler.Requests[0].Url);
        Assert.EndsWith(NetworkId + "?api-version=2026-03-01", handler.Requests[1].Url);
    }

    [Theory]
    [InlineData("https://example.invalid/")]
    [InlineData("//other.invalid")]
    [InlineData(StorageId + "/listKeys")]
    [InlineData(StorageId + "/secrets/private")]
    [InlineData(StorageId + "/../listKeys")]
    [InlineData(StorageId + "%2FlistKeys")]
    [InlineData(StorageId + "#fragment")]
    [InlineData(StorageId + "?api-version=other")]
    [InlineData(StorageId + "\\bad")]
    [InlineData(Prefix + "Microsoft.Storage/storageAccounts/wrong")]
    [InlineData(Prefix + "Microsoft.Web/sites/stsampleprod001")]
    public async Task UnsafeAndMismatchedAddressesAreRejectedBeforeAuthentication(string id) =>
        await Rejected(Storage, Bind(id));

    [Theory]
    [InlineData("10.0.0.0/16", CheckStatus.PASS)]
    [InlineData("10.1.0.0/16", CheckStatus.FAIL)]
    public async Task MultipleSubscriptionsAndUnregisteredTypesMatchOfflineResults(string prefix, CheckStatus status)
    {
        const string second = "22222222-2222-2222-2222-222222222222";
        string yaml = Mixed.Replace(Subscription, "${SUBSCRIPTION_A}")
            .Replace("resources:", """
                  - id: second
                    name: second
                    provider: azure
                    scope: {subscriptionId: "${SUBSCRIPTION_B}", resourceGroup: rg-sample-prod}
                resources:
                """)
            .Replace("name: vnet-sample\n    target: main", "name: vnet-sample\n    target: second")
            .Replace("Microsoft.Network/virtualNetworks", "Microsoft.Fiction/widgets");
        string alternate = NetworkId.Replace(Subscription, second).Replace("Microsoft.Network/virtualNetworks", "Microsoft.Fiction/widgets");
        string map = Both.Replace(NetworkId, alternate);
        Assert.Empty(CheckOffline(yaml, map, 0));
        Assert.Equal(new PreflightDiagnostic("placeholderConflict", "/resources/1"),
            Assert.Single(CheckOffline(yaml.Replace("SUBSCRIPTION_B", "SUBSCRIPTION_A"), map, 1)));
        var network = new { properties = new { addressSpace = new { addressPrefixes = new[] { prefix } } } };
        string snapshot = JsonSerializer.Serialize(new
        {
            resources = new Dictionary<string, object>
            {
                ["network"] = network,
                ["storage-main"] = JsonSerializer.Deserialize<JsonElement>(Response)
            }
        });
        using var handler = new FakeHandler(i => Ok(i == 1 ? Response : JsonSerializer.Serialize(network)));
        var result = await ArmTest.RunAsync(yaml, map, new FakeCredential(), handler);
        Assert.Equal(status, result.Status);
        Assert.Equal(OfflineTest.Run(yaml, snapshot).Checks, result.Checks);
        Assert.Equal(["storage-main", "network"], result.Checks.Select(c => c.ResourceId));
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal($"https://management.azure.com{alternate}?api-version=2026-03-01", handler.Requests[1].Url);
        await Rejected(yaml.Replace("SUBSCRIPTION_B", "SUBSCRIPTION_A"), map);
    }

    [Fact]
    public async Task EntirePlanMustBeValidBeforeTheFirstRequest()
    {
        await Rejected(Storage, "{}");
        await Rejected(Storage, "not json");
        await Rejected(Storage, Bind(version: "2025-08-02"));
        await Rejected(Storage, Bind().Replace("rg-sample-prod", "wrong-group"));
        await Rejected(Storage, Bind().Replace(Subscription, Guid.Empty.ToString()));
        await Rejected(Storage, Bind().Replace("\"resources\":", "\"resources\":{},\"resources\":"));
        await Rejected(Storage, Both);
        await Rejected(Mixed, Bind());
        await Rejected(Mixed, Both.Replace(NetworkId, NetworkId + "/subnets/example"));
        await Rejected(Mixed, Both.Replace(Subscription, "22222222-2222-2222-2222-222222222222"));
        await Rejected(Mixed, Both.Replace("2026-03-01", "2026-03-01&extra=true"));
        await Rejected(Storage.Replace(Version, "2025-02-30"), Bind(version: "2025-02-30"));
        await Rejected(Storage.Replace("storageAccounts", "secrets"), Bind(StorageId.Replace("storageAccounts", "secrets")));
        await Rejected(File.ReadAllText(Sample("mixed-targets.yaml")), Both);
        await Rejected(File.ReadAllText(Sample("invalid.yaml")), Bind(), "invalidDesign");
    }

    private static async Task Rejected(string yaml, string map, string reason = "invalidBindings")
    {
        var auth = new FakeCredential();
        using var handler = new FakeHandler(_ => Ok(Response));
        var report = await ArmTest.RunAsync(yaml, map, auth, handler);
        Assert.Equal(CheckStatus.ERROR, report.Status);
        Assert.Equal(reason, Assert.Single(report.Checks).Reason);
        Assert.Empty(auth.Scopes);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void DefaultTransportDoesNotFollowRedirectsOrUseCookies()
    {
        using var handler = ArmTest.CreateHandler();
        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
    }

    [Theory]
    [InlineData(200, "invalidResponse")]
    [InlineData(204, "collectionFailed")]
    [InlineData(302, "collectionFailed")]
    [InlineData(307, "collectionFailed")]
    [InlineData(308, "collectionFailed")]
    [InlineData(401, "accessDenied")]
    [InlineData(403, "accessDenied")]
    [InlineData(404, "resourceNotFound")]
    [InlineData(429, "throttled")]
    [InlineData(500, "collectionFailed")]
    public async Task NeverTreatsAcquisitionErrorsAsConfigurationDrift(int code, string reason)
    {
        using var handler = new FakeHandler(_ => new HttpResponseMessage((HttpStatusCode)code)
        {
            Content = new StringContent(Bad),
            Headers = { Location = new Uri("https://example.invalid/" + Bad) }
        });
        var result = await ArmTest.RunAsync(Storage, Bind(), new FakeCredential(), handler);
        Assert.Single(handler.Requests);
        Assert.Equal(CheckStatus.ERROR, result.Status);
        Assert.Equal(reason, Assert.Single(result.Checks).Reason);
        Assert.DoesNotContain(Bad, JsonSerializer.Serialize(result));
    }

    [Fact]
    public void CollectionFailureIsReportedOnceWithRequirementsAndNoResponseData()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string report = Path.Combine(directory.FullName, "report.html");
            string evidence = Path.Combine(directory.FullName, "evidence.json");
            string bindings = Path.Combine(directory.FullName, "bindings.json");
            File.WriteAllText(bindings, Bind());
            using var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
            { Content = new StringContent(Bad) });
            using var writer = new StringWriter();
            Assert.Equal(2, Program.Run(["test", Sample("storage.yaml"), "--azure", bindings,
                "--report", report, "--evidence", evidence], writer, TextWriter.Null,
                (yaml, json) => ArmTest.RunAsync(yaml, json, new FakeCredential(), handler)));
            Assert.Single(handler.Requests);
            var data = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(evidence));
            Assert.Equal("azure", data.GetProperty("source").GetString());
            Assert.Equal(1, data.GetProperty("result").GetProperty("summary").GetProperty("error").GetInt32());
            foreach (string content in new[] { File.ReadAllText(report), data.GetRawText() })
            {
                Assert.Contains("storage-main", content);
                Assert.Contains("SEC-001", content);
                Assert.Contains("accessDenied", content);
                Assert.DoesNotContain(Bad, content);
                Assert.DoesNotContain(Subscription, content);
            }
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"id":"unexpected"}""")]
    [InlineData("""{"error":{"message":"hidden-detail"}}""")]
    [InlineData("""{"location":null,"location":"japaneast"}""")]
    [InlineData("""{"x":"\uD800"}""")]
    public async Task MalformedOrUnrelatedResponsesCannotPass(string body)
    {
        using var handler = new FakeHandler(_ => Ok(body));
        var result = await ArmTest.RunAsync(Storage, Bind(), new FakeCredential(), handler);
        Assert.Equal("invalidResponse", Assert.Single(result.Checks).Reason);
    }

    [Theory]
    [InlineData("invalidBindings", 2)]
    [InlineData("authenticationFailed", 2)]
    [InlineData("collectionTimeout", 2)]
    [InlineData("collectionFailed", 2)]
    [InlineData("valueMismatch", 1)]
    [InlineData("exists", 0)]
    public void CliReturnsSafeTextAndSchemaConformantJson(string reason, int exit)
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, reason == "invalidBindings" ? Bind(version: Bad) : Bind());
            foreach (string format in new[] { "json", "text" })
            {
                var auth = new FakeCredential(reason == "authenticationFailed");
                using var handler = new FakeHandler(_ => reason switch
                {
                    "collectionTimeout" => throw new TaskCanceledException(Bad),
                    "collectionFailed" => throw new HttpRequestException(StorageId + Bad),
                    "valueMismatch" => Ok(Response.Replace("japaneast", Bad)),
                    _ => Ok(Response)
                });
                using var output = new StringWriter();
                using var error = new StringWriter();
                int code = Program.Run(["test", Sample("storage.yaml"), "--azure", file, "--format", format],
                    output, error, (yaml, data) => ArmTest.RunAsync(yaml, data, auth, handler));
                Assert.Equal(exit, code);
                Assert.Empty(error.ToString());
                string text = output.ToString();
                Assert.Contains(reason, text);
                Assert.DoesNotContain(Subscription, text);
                Assert.DoesNotContain(Bad, text);
                Assert.DoesNotContain("japaneast", text);
                if (format == "json")
                    CheckSchema("test-result", text);
                if (reason == "invalidBindings")
                    Assert.Empty(auth.Scopes);
                if (reason is "invalidBindings" or "authenticationFailed")
                    Assert.Empty(handler.Requests);
            }
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void OfflineModeNeverInvokesAzureAndSourcesAreExclusive()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int calls = 0;
        Task<ComparisonResult> Unexpected(string yaml, string bindings)
        {
            calls++;
            throw new InvalidOperationException();
        }
        string[] args = ["test", Sample("storage.yaml"), "--snapshot", Sample("offline/storage.json")];
        Assert.Equal(0, Program.Run(args, output, error, Unexpected));
        Assert.Equal(2, Program.Run([.. args, "--azure", "unread.local.json"], output, error, Unexpected));
        Assert.Equal(0, calls);
    }
}
