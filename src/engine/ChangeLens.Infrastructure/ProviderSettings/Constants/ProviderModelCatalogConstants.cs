namespace ChangeLens.Infrastructure.ProviderSettings.Constants;

/// <summary>
///     Provides the stable values for the bundled provider model catalog.
/// </summary>
internal static class ProviderModelCatalogConstants
{
    /// <summary>
    ///     The manifest resource name of the bundled catalog.
    /// </summary>
    internal const string ResourceName = "ChangeLens.Infrastructure.ProviderSettings.Catalog.model-catalog.json";

    /// <summary>
    ///     The maximum accepted catalog size in bytes.
    /// </summary>
    internal const int MaximumCatalogBytes = 2 * 1024 * 1024;

    /// <summary>
    ///     The top-level catalog version property.
    /// </summary>
    internal const string VersionProperty = "version";

    /// <summary>
    ///     The top-level catalog source property.
    /// </summary>
    internal const string SourceProperty = "source";

    /// <summary>
    ///     The top-level retrieval date property.
    /// </summary>
    internal const string RetrievedAtProperty = "retrievedAt";

    /// <summary>
    ///     The top-level providers property.
    /// </summary>
    internal const string ProvidersProperty = "providers";

    /// <summary>
    ///     The top-level incompatible-model identifiers property.
    /// </summary>
    internal const string IncompatibleModelsProperty = "incompatibleModels";

    /// <summary>
    ///     The model identifier property.
    /// </summary>
    internal const string IdentifierProperty = "id";

    /// <summary>
    ///     The model display name property.
    /// </summary>
    internal const string DisplayNameProperty = "name";

    /// <summary>
    ///     The input modalities property.
    /// </summary>
    internal const string InputModalitiesProperty = "inputModalities";

    /// <summary>
    ///     The output modalities property.
    /// </summary>
    internal const string OutputModalitiesProperty = "outputModalities";

    /// <summary>
    ///     The structured-output capability property.
    /// </summary>
    internal const string StructuredOutputProperty = "structuredOutput";

    /// <summary>
    ///     The context-window token property.
    /// </summary>
    internal const string ContextWindowTokensProperty = "contextWindowTokens";

    /// <summary>
    ///     The maximum output-token property.
    /// </summary>
    internal const string MaxOutputTokensProperty = "maxOutputTokens";

    /// <summary>
    ///     The optional input-token limit property.
    /// </summary>
    internal const string InputLimitTokensProperty = "inputLimitTokens";

    /// <summary>
    ///     The format of the retrieval date stored in the catalog.
    /// </summary>
    internal const string RetrievedAtFormat = "yyyy-MM-dd";
}
