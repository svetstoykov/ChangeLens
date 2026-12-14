using ChangeLens.Core.Analysis.EvidenceBinder.Models;
using ChangeLens.Core.Analysis.Shared.Constants;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Core.ProviderSettings.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.ProviderSettings.Helpers;

/// <summary>
///     Validates model identifiers and token limits for catalog and manually entered models.
/// </summary>
public static class ProviderModelValidator
{
    /// <summary>
    ///     Validates one provider, model identifier, and set of declared limits.
    /// </summary>
    /// <param name="selection">The selection to validate. Cannot be <see langword="null" />.</param>
    /// <param name="snapshot">The bundled catalog used to resolve manual-entry eligibility. Cannot be <see langword="null" />.</param>
    /// <param name="binderOptions">The configured evidence binder budget. Cannot be <see langword="null" />.</param>
    /// <returns>
    ///     A successful result when the selection satisfies every rule; otherwise, a validation failure that names the
    ///     offending field without its value.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="selection" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="snapshot" /> is <see langword="null" />.
    ///     -or-
    ///     <paramref name="binderOptions" /> is <see langword="null" />.
    /// </exception>
    public static Result Validate(
        ProviderModelSelection selection,
        ProviderModelCatalogSnapshot snapshot,
        EvidenceBinderOptions binderOptions)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(binderOptions);

        if (!ProviderSettingsConstants.SupportedProviders.Contains(selection.Provider))
        {
            return Invalid("provider", "must be a supported provider identifier.", ProviderSettingsErrorCode.InvalidProvider);
        }

        if (!IsValidModelIdentifier(selection.Model))
        {
            return Invalid(
                "model",
                "must be trimmed, nonempty, single line, and at most 256 characters.",
                ProviderSettingsErrorCode.InvalidModel);
        }

        var limits = ValidateLimits(
            selection.ContextWindowTokens,
            selection.MaxOutputTokens,
            selection.InputLimitTokens,
            binderOptions);
        if (limits.IsFailure)
        {
            return limits;
        }

        if (snapshot.Models.Any(model => IsSameModel(model, selection.Provider, selection.Model)))
        {
            return Result.Success();
        }

        if (IsKnownIncompatible(snapshot, selection.Provider, selection.Model))
        {
            return Invalid(
                "model",
                "is a catalog model that is incompatible with ChangeLens.",
                ProviderSettingsErrorCode.IncompatibleModel);
        }

        if (!ProviderSettingsConstants.ManualEntryProviders.Contains(selection.Provider))
        {
            return Invalid(
                "model",
                "must be a catalog model for this provider.",
                ProviderSettingsErrorCode.ManualEntryNotAllowed);
        }

        return Result.Success();
    }

    /// <summary>
    ///     Validates declared context, output, and optional input limits against the shared limit rules.
    /// </summary>
    /// <param name="contextWindowTokens">The declared context-window size in tokens.</param>
    /// <param name="maxOutputTokens">The declared maximum output-token count.</param>
    /// <param name="inputLimitTokens">The optional declared input-token ceiling.</param>
    /// <param name="binderOptions">The configured evidence binder budget. Cannot be <see langword="null" />.</param>
    /// <returns>
    ///     A successful result when every limit satisfies its rule; otherwise, a validation failure that names the
    ///     offending field without its value.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="binderOptions" /> is <see langword="null" />.</exception>
    public static Result ValidateLimits(
        int contextWindowTokens,
        int maxOutputTokens,
        int? inputLimitTokens,
        EvidenceBinderOptions binderOptions)
    {
        ArgumentNullException.ThrowIfNull(binderOptions);

        if (contextWindowTokens <= 0)
        {
            return Invalid("contextWindowTokens", "must be positive.", ProviderSettingsErrorCode.InvalidLimits);
        }

        if (maxOutputTokens <= 0 || maxOutputTokens > contextWindowTokens)
        {
            return Invalid(
                "maxOutputTokens",
                "must be positive and at most contextWindowTokens.",
                ProviderSettingsErrorCode.InvalidLimits);
        }

        if (contextWindowTokens < binderOptions.ContextWindowTokens)
        {
            return Invalid(
                "contextWindowTokens",
                "must be at least the configured binder window.",
                ProviderSettingsErrorCode.InvalidLimits);
        }

        if (inputLimitTokens is { } input)
        {
            if (input <= 0 || input > contextWindowTokens)
            {
                return Invalid(
                    "inputLimitTokens",
                    "must be positive and at most contextWindowTokens when present.",
                    ProviderSettingsErrorCode.InvalidLimits);
            }

            if (input < GetReservedInputTokens(binderOptions))
            {
                return Invalid(
                    "inputLimitTokens",
                    "must be at least the reserved input budget.",
                    ProviderSettingsErrorCode.InvalidLimits);
            }
        }

        return Result.Success();
    }

    /// <summary>
    ///     Gets the token budget reserved for evidence binder input.
    /// </summary>
    /// <param name="binderOptions">The configured evidence binder budget. Cannot be <see langword="null" />.</param>
    /// <returns>The reserved input budget in tokens.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="binderOptions" /> is <see langword="null" />.</exception>
    public static int GetReservedInputTokens(EvidenceBinderOptions binderOptions)
    {
        ArgumentNullException.ThrowIfNull(binderOptions);

        return Math.Max(1, (int)Math.Ceiling(binderOptions.EffectiveMaximumBinderCharacters / ModelBudgetConstants.CharactersPerToken));
    }

    /// <summary>
    ///     Determines whether a model identifier is trimmed, nonempty, single line, and within the length bound.
    /// </summary>
    /// <param name="model">The model identifier to inspect. Cannot be <see langword="null" />.</param>
    /// <returns><see langword="true" /> when the identifier satisfies every model field rule; otherwise, <see langword="false" />.</returns>
    public static bool IsValidModelIdentifier(string model) =>
        !string.IsNullOrEmpty(model)
        && model.Length <= ProviderSettingsConstants.MaximumModelLength
        && string.Equals(model, model.Trim(), StringComparison.Ordinal)
        && model.AsSpan().IndexOfAny('\r', '\n') < 0;

    private static bool IsSameModel(CatalogModel model, string provider, string identifier) =>
        string.Equals(model.Provider, provider, StringComparison.Ordinal)
        && string.Equals(model.Identifier, identifier, StringComparison.Ordinal);

    private static bool IsKnownIncompatible(ProviderModelCatalogSnapshot snapshot, string provider, string identifier) =>
        snapshot.IncompatibleIdentifiers.TryGetValue(provider, out var identifiers)
        && identifiers.Contains(identifier, StringComparer.Ordinal);

    private static Result Invalid(string field, string requirement, string code) =>
        Result.Fail(OperationError.Validation($"The provider settings field '{field}' {requirement}", code));
}
