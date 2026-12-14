namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Defines the embedded resource names of the request-kind schemas.
/// </summary>
internal static class ModelCompletionSchemaConstants
{
    /// <summary>
    ///     The probe schema resource.
    /// </summary>
    internal const string ProbeResource =
        "ChangeLens.Infrastructure.ModelCompletion.Schemas.probe.schema.json";

    /// <summary>
    ///     The curation schema resource.
    /// </summary>
    internal const string CurationResource =
        "ChangeLens.Infrastructure.ModelCompletion.Schemas.curation.schema.json";

    /// <summary>
    ///     The review schema resource.
    /// </summary>
    internal const string ReviewResource =
        "ChangeLens.Infrastructure.ModelCompletion.Schemas.review.schema.json";

    /// <summary>
    ///     The claim-checking schema resource.
    /// </summary>
    internal const string ClaimCheckingResource =
        "ChangeLens.Infrastructure.ModelCompletion.Schemas.claim-checking.schema.json";
}
