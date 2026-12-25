using System.Text.Json;

namespace InfraSpecKit.Core;

public static class OfflineTest
{
    public static ComparisonResult Run(string yaml, string snapshot)
    {
        var resources = ResourceTest.Prepare(yaml);
        return resources is null ? ComparisonResult.Error("invalidDesign") : Run(resources, snapshot);
    }

    internal static ComparisonResult Run(IReadOnlyList<ResourceTest> resources, string snapshot)
    {
        var checks = new List<ConfigurationCheck>();
        try
        {
            using var document = StrictJson.Parse(snapshot);
            var bindings = SnapshotBindings.Bind(resources, document.RootElement);
            if (bindings.Errors.Count > 0)
                return ComparisonResult.Error("invalidSnapshot");

            for (int i = 0; i < resources.Count; i++)
            {
                var (actual, reason) = bindings.Entries[i];
                if (reason is null)
                    checks.AddRange(resources[i].Compare(actual).Checks);
                else if (reason == "excluded")
                    checks.Add(new(Redaction.Text(resources[i].Id), "", null, CheckStatus.SKIP, reason));
                else
                    checks.AddRange(resources[i].Error(reason).Checks);
            }
        }
        catch (JsonException)
        {
            return ComparisonResult.Error("invalidSnapshot");
        }
        return new(checks);
    }
}
