using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;

namespace ChangeLens.Infrastructure.IntegrationTests.ProviderSettings.Support;

/// <summary>
///     Provides the synthetic catalog records and shipped binder settings shared by provider model tests.
/// </summary>
internal static class ProviderModelFixtures
{
    /// <summary>
    ///     The evidence binder context window shipped in <c>appsettings.json</c>.
    /// </summary>
    internal const int ShippedContextWindowTokens = 170_000;

    /// <summary>
    ///     The curator output reserve shipped in <c>appsettings.json</c>.
    /// </summary>
    internal const int ShippedCuratorOutputCharacters = 312_000;

    /// <summary>
    ///     The reserved input budget in tokens derived from the shipped binder settings.
    /// </summary>
    internal const int ShippedReservedInputTokens = 69_077;

    /// <summary>
    ///     The retrieval date stored in the bundled snapshot.
    /// </summary>
    internal static DateOnly SnapshotRetrievedAt { get; } = new(2026, 12, 14);

    /// <summary>
    ///     Creates the shipped evidence binder budget.
    /// </summary>
    /// <returns>Fresh binder options matching the shipped application configuration.</returns>
    internal static EvidenceBinderOptions CreateBinderOptions() => new()
    {
        ContextWindowTokens = ShippedContextWindowTokens,
        CuratorOutputCharacters = ShippedCuratorOutputCharacters,
    };

    /// <summary>
    ///     Creates one synthetic catalog record with compatible defaults.
    /// </summary>
    /// <param name="provider">The ChangeLens provider identifier.</param>
    /// <param name="identifier">The exact model identifier.</param>
    /// <param name="displayName">The display name.</param>
    /// <param name="inputModalities">The accepted input modalities.</param>
    /// <param name="outputModalities">The produced output modalities.</param>
    /// <param name="structuredOutput">The declared structured-output capability.</param>
    /// <param name="contextWindowTokens">The context-window size in tokens.</param>
    /// <param name="maxOutputTokens">The maximum output-token count.</param>
    /// <param name="inputLimitTokens">The optional separate input-token ceiling.</param>
    /// <returns>The synthetic catalog record.</returns>
    internal static CatalogModel CreateModel(
        string provider = ProviderSettingsConstants.OpenAiProvider,
        string identifier = "provider/model-1",
        string displayName = "Model One",
        IReadOnlyList<string>? inputModalities = null,
        IReadOnlyList<string>? outputModalities = null,
        bool? structuredOutput = true,
        int contextWindowTokens = 200_000,
        int maxOutputTokens = 8_192,
        int? inputLimitTokens = null) =>
        new(
            provider,
            identifier,
            displayName,
            inputModalities ?? ["text"],
            outputModalities ?? ["text"],
            structuredOutput,
            contextWindowTokens,
            maxOutputTokens,
            inputLimitTokens);

    /// <summary>
    ///     Creates one catalog snapshot around the supplied records.
    /// </summary>
    /// <param name="models">The filtered model records.</param>
    /// <param name="incompatibleIdentifiers">The capability-incompatible identifiers keyed by provider, or <see langword="null" />.</param>
    /// <returns>The synthetic snapshot.</returns>
    internal static ProviderModelCatalogSnapshot CreateSnapshot(
        IReadOnlyList<CatalogModel> models,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? incompatibleIdentifiers = null) =>
        new(
            ProviderSettingsConstants.CurrentCatalogVersion,
            ProviderSettingsConstants.CatalogSource,
            SnapshotRetrievedAt,
            models,
            incompatibleIdentifiers ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal));

    /// <summary>
    ///     Creates one provider model selection with compatible defaults.
    /// </summary>
    /// <param name="provider">The ChangeLens provider identifier.</param>
    /// <param name="model">The model identifier.</param>
    /// <param name="contextWindowTokens">The declared context-window size in tokens.</param>
    /// <param name="maxOutputTokens">The declared maximum output-token count.</param>
    /// <param name="inputLimitTokens">The optional declared input-token ceiling.</param>
    /// <returns>The model selection.</returns>
    internal static ProviderModelSelection CreateSelection(
        string provider = ProviderSettingsConstants.OpenAiProvider,
        string model = "provider/model-1",
        int contextWindowTokens = 200_000,
        int maxOutputTokens = 8_192,
        int? inputLimitTokens = null) =>
        new(provider, model, contextWindowTokens, maxOutputTokens, inputLimitTokens);
}
