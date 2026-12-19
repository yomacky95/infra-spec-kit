using System.Text.Json;
using InfraSpecKit.Cli;
using InfraSpecKit.Cli.Azure;
using InfraSpecKit.Core;
using Xunit;

namespace InfraSpecKit.Tests;

public sealed partial class ArmTestTests
{
    private static IReadOnlyList<PreflightDiagnostic> CheckOffline(string yaml, string? bindings, int exit,
        bool bothSources = false)
    {
        using var handler = new FakeHandler(_ => Ok(Response));
        var credential = new FakeCredential();
        int calls = 0;
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string design = Path.Combine(directory.FullName, "hidden-design.yaml");
            string mapping = Path.Combine(directory.FullName, "hidden-map.json");
            File.WriteAllText(design, yaml);
            if (bindings is not null)
                File.WriteAllText(mapping, bindings);

            string Run(string format)
            {
                using var output = new StringWriter();
                using var error = new StringWriter();
                string[] args = ["preflight", design, "--azure", mapping, "--format", format];
                if (bothSources)
                    args = [.. args, "--snapshot", Sample("offline/storage.json")];
                int code = Program.Run(args, output, error, (spec, map) =>
                {
                    calls++;
                    return ArmTest.RunAsync(spec, map, credential, handler);
                });
                Assert.Equal(0, calls);
                Assert.Empty(credential.Scopes);
                Assert.Empty(handler.Requests);
                Assert.Equal(exit, code);
                string combined = output.ToString() + error.ToString();
                foreach (var marker in new[] { "hidden-", Subscription, "22222222-2222-2222-2222-222222222222",
                    "/subscriptions/", "https://", "rg-sample-prod", "storage-main", "stsampleprod001",
                    "Microsoft.Storage", "vnet-sample", "japaneast", Version, "AZURE_SUBSCRIPTION_ID", "PASS" })
                    Assert.DoesNotContain(marker, combined, StringComparison.OrdinalIgnoreCase);
                if (bothSources)
                {
                    Assert.Empty(output.ToString());
                    Assert.Contains("preflight <file>", error.ToString());
                }
                else
                    Assert.Empty(error.ToString());
                return output.ToString();
            }

            string json = Run("json");
            string text = Run("text");
            if (bothSources)
                return [];
            CheckSchema("preflight", json);
            var result = JsonSerializer.Deserialize<PreflightResult>(json, JsonSerializerOptions.Web)!;
            Assert.Equal("azure", result.Scope);
            Assert.Equal(exit switch { 0 => "ready", 1 => "invalid", _ => "error" }, result.Status);
            Assert.Equal(["resourceExistence", "permissions", "getResponseSafety"], result.NotChecked);
            Assert.Contains($"Preflight (azure): {result.Status}", text);
            Assert.Contains("Test not run", text);
            Assert.Contains("Resource existence, permissions and GET response safety were not checked", text);
            foreach (var diagnostic in result.Diagnostics)
            {
                Assert.Contains(diagnostic.Code, text);
                if (diagnostic.Path is not null)
                    Assert.Contains(diagnostic.Path, text);
            }
            return result.Diagnostics;
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void ValidBindingsNeverEnterTheCollectionPath()
    {
        string sample = File.ReadAllText(Sample("offline/storage.bindings.json"));
        CheckSchema("azure-bindings", sample);
        Assert.Empty(CheckOffline(Storage, sample, 0));
        Assert.Empty(CheckOffline(Mixed, Both, 0));
        Assert.Empty(CheckOffline(Storage.Replace(Version, Version + "-preview"),
            Bind(version: Version + "-preview"), 0));
        Assert.Empty(CheckOffline(Storage, Bind(StorageId.Replace("stsampleprod001", "STSAMPLEPROD001")), 0));
        Assert.Empty(CheckOffline(Storage, Bind(), 2, bothSources: true));
        Assert.Equal("ISK001", Assert.Single(CheckOffline(Storage, null, 2)).Code);
    }

    [Fact]
    public void SchemaRequiresOfflineLimitsOnlyForAzureAndRejectsCrossScopeDiagnostics()
    {
        var contract = Json.Schema.JsonSchema.FromText(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "preflight.schema.json")));
        var result = new PreflightResult("invalid", 1, [new("missingBinding", "/resources/0")])
        {
            Scope = "azure",
            NotChecked = ["resourceExistence", "permissions", "getResponseSafety"]
        };
        bool Valid(PreflightResult value) =>
            contract.Evaluate(JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web)).IsValid;

        Assert.True(Valid(result));
        Assert.False(Valid(result with { NotChecked = null }));
        Assert.False(Valid(result with { Scope = "snapshot", NotChecked = null }));
        Assert.False(Valid(result with { Diagnostics = [new("missingResource", "/resources/0")] }));
        Assert.False(Valid(result with { Diagnostics = [new("missingBinding", StorageId)] }));
    }

    [Theory]
    [InlineData("hidden-broken", "invalidJson")]
    [InlineData("""{"resources":{},"resources":{}}""", "duplicateKey")]
    [InlineData("""{"resources":{"hidden-a":{},"hidden-\u0061":{}}}""", "duplicateKey")]
    [InlineData("{}", "invalidBindings")]
    [InlineData("""{"resources":[]}""", "invalidBindings")]
    [InlineData("""{"resources":{},"hidden-extra":"hidden-data"}""", "invalidBindings")]
    [InlineData("""{"resources":{}}""", "missingBinding", "/resources/0")]
    [InlineData("""{"resources":{"storage-main":null}}""", "invalidBinding", "/resources/0")]
    [InlineData("""{"resources":{"storage-main":{"resourceId":"hidden-id"}}}""", "invalidBinding", "/resources/0")]
    public async Task MalformedMappingsFailOfflineAndBeforeAuthentication(string json, string code, string? path = null)
    {
        Assert.Equal(new PreflightDiagnostic(code, path), Assert.Single(CheckOffline(Storage, json, 1)));
        await Rejected(Storage, json);
    }

    [Theory]
    [InlineData("https://hidden-host/example", "invalidResourceId")]
    [InlineData(StorageId + "/children/hidden-item", "invalidResourceId")]
    [InlineData(StorageId + "?hidden-key=hidden-value", "invalidResourceId")]
    [InlineData(StorageId + "%2FlistKeys", "invalidResourceId")]
    [InlineData(StorageId + "/../listKeys", "invalidResourceId")]
    [InlineData(Prefix + "Microsoft.Storage/storageAccounts/hidden-name", "nameMismatch")]
    [InlineData(Prefix + "Microsoft.Web/sites/stsampleprod001", "resourceTypeMismatch")]
    public async Task UnsafeOrMismatchedIdsAreRejectedWithoutEchoingTheAddress(string id, string reason)
    {
        Assert.Equal(new PreflightDiagnostic(reason, "/resources/0"), Assert.Single(CheckOffline(Storage, Bind(id), 1)));
        await Rejected(Storage, Bind(id));
    }

    [Fact]
    public async Task ResourceErrorsHaveStablePositionsAndBlockTheEntireGetPlan()
    {
        async Task Invalid(string yaml, string json, string reason, int index = 0)
        {
            Assert.Equal(new PreflightDiagnostic(reason, $"/resources/{index}"), Assert.Single(CheckOffline(yaml, json, 1)));
            await Rejected(yaml, json);
        }

        await Invalid(Storage, Bind(version: "2025-09-01"), "apiVersionMismatch");
        await Invalid(Storage.Replace(Version, "2025-02-30"), Bind(version: "2025-02-30"), "invalidApiVersion");
        await Invalid(Storage, Bind().Replace(Subscription, Guid.Empty.ToString()), "invalidSubscription");
        await Invalid(Storage, Bind().Replace("rg-sample-prod", "hidden-group"), "resourceGroupMismatch");
        await Invalid(Mixed, Both.Replace(NetworkId, NetworkId.Replace(Subscription, "22222222-2222-2222-2222-222222222222")),
            "subscriptionMismatch", 1);
        await Invalid(Mixed, Both.Replace(NetworkId, StorageId.Replace("stsampleprod001", "STSAMPLEPROD001")),
            "duplicateResourceId", 1);
        await Invalid(Storage.Replace("storageAccounts", "secrets"), Bind().Replace("storageAccounts", "secrets"), "restrictedType");
        await Invalid(Storage.Replace("storage-main", StorageId), Bind().Replace("storage-main", StorageId), "invalidLogicalId");
        await Invalid(Mixed, Bind(), "missingBinding", 1);
        var mixedProviders = File.ReadAllText(Sample("mixed-targets.yaml"));
        var map = Both.Replace("storage-main", "orders").Replace("\"network\"", "\"integration\"")
            .Replace("rg-sample-prod", "rg-warehouse").Replace("stsampleprod001", "stsampleorders001");
        await Invalid(mixedProviders, map, "unsupportedProvider", 1);
    }

    [Fact]
    public void ReportsDesignThenMappingInDesignOrderWithoutUnknownIds()
    {
        string yaml = Mixed + "\n    assertions:\n      - {id: hidden-rule, operator: exists, path: '$..hidden-key'}";
        string map = Both.Replace("storage-main", "hidden-extra").Replace(NetworkId, NetworkId + "/children/hidden-item");
        Assert.Equal([
            new PreflightDiagnostic("invalidOrUnsupportedPath", "/resources/1/assertions/0/path"),
            new PreflightDiagnostic("missingBinding", "/resources/0"),
            new PreflightDiagnostic("invalidResourceId", "/resources/1"),
            new PreflightDiagnostic("unexpectedBinding")
        ], CheckOffline(yaml, map, 1));
        Assert.Equal("ISK101", Assert.Single(CheckOffline("resources: [", "hidden-broken", 1)).Code);
    }
}
