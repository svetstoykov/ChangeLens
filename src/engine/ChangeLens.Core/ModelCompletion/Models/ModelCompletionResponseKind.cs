namespace ChangeLens.Core.ModelCompletion.Models;

/// <summary>
///     Defines the provider-neutral structured-output kind a completion request expects.
/// </summary>
public enum ModelCompletionResponseKind
{
    /// <summary>
    ///     The fixed readiness acknowledgement used by provider settings.
    /// </summary>
    Probe,

    /// <summary>
    ///     The curator mental-model draft.
    /// </summary>
    Curation,

    /// <summary>
    ///     The reviewer findings draft.
    /// </summary>
    Review,

    /// <summary>
    ///     The claim-checking verdict reply.
    /// </summary>
    ClaimChecking,
}
