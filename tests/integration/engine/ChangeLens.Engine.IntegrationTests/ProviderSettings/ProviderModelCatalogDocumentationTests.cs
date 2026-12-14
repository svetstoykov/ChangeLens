using System.Text.Json;
using ChangeLens.Engine.IntegrationTests.Support;
using Xunit;

namespace ChangeLens.Engine.IntegrationTests.ProviderSettings;

/// <summary>
///     Verifies the bundled catalog README documents its source, refresh procedure, and license.
/// </summary>
public sealed class ProviderModelCatalogDocumentationTests
{
    /// <summary>
    ///     Verifies the README states the source and retrieval date, lists the kept fields and refresh steps, records the
    ///     per-release refresh rule, and includes the models.dev MIT notice.
    /// </summary>
    [Fact]
    public void CatalogReadme_DocumentsSourceFieldsRefreshAndLicense()
    {
        var catalogDirectory = Path.Combine(
            RepositoryPaths.Root, "src", "engine", "ChangeLens.Infrastructure", "ProviderSettings", "Catalog");
        var readme = File.ReadAllText(Path.Combine(catalogDirectory, "README.md"));
        using var snapshot = JsonDocument.Parse(File.ReadAllText(Path.Combine(catalogDirectory, "model-catalog.json")));
        var retrievedAt = snapshot.RootElement.GetProperty("retrievedAt").GetString();

        Assert.Contains("https://models.dev/api.json", readme, StringComparison.Ordinal);
        Assert.Contains(retrievedAt!, readme, StringComparison.Ordinal);
        Assert.Contains("when preparing each app release", readme, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("dotnet test src/engine/ChangeLens.slnx --configuration Debug", readme, StringComparison.Ordinal);
        Assert.Contains("structuredOutput", readme, StringComparison.Ordinal);
        Assert.Contains("contextWindowTokens", readme, StringComparison.Ordinal);
        Assert.Contains("maxOutputTokens", readme, StringComparison.Ordinal);
        Assert.Contains("inputLimitTokens", readme, StringComparison.Ordinal);
        Assert.Contains("MIT License", readme, StringComparison.Ordinal);
        Assert.Contains("Permission is hereby granted, free of charge", readme, StringComparison.Ordinal);
        Assert.Contains("THE SOFTWARE IS PROVIDED \"AS IS\"", readme, StringComparison.Ordinal);
    }
}
