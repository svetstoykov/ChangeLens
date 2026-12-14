namespace ChangeLens.Core.ProviderSettings.Models;

/// <summary>
///     Represents one immutable AI provider profile.
/// </summary>
/// <remarks>
///     <para>
///         A profile pairs a provider with the connection that provider supports and the model limits and credentials that
///         connection needs. The revision is an opaque caller-supplied identifier that is never derived from the API key.
///     </para>
///     <para>The string representation omits the API key.</para>
/// </remarks>
/// <param name="Version">The profile schema version.</param>
/// <param name="Revision">The opaque, nonempty profile revision. Cannot be <see langword="null" />.</param>
/// <param name="Provider">The provider identifier. Cannot be <see langword="null" />.</param>
/// <param name="Connection">The provider connection identifier. Cannot be <see langword="null" />.</param>
/// <param name="Model">The model identifier. Cannot be <see langword="null" />.</param>
/// <param name="ContextWindowTokens">The model context-window size in tokens.</param>
/// <param name="MaxOutputTokens">The maximum output-token request.</param>
/// <param name="InputLimitTokens">The optional input-token limit.</param>
/// <param name="Port">The optional local provider port.</param>
/// <param name="ApiKey">The optional hosted provider API key.</param>
public sealed record ProviderProfile(
    int Version,
    string Revision,
    string Provider,
    string Connection,
    string Model,
    int ContextWindowTokens,
    int MaxOutputTokens,
    int? InputLimitTokens = null,
    int? Port = null,
    string? ApiKey = null)
{
    /// <summary>
    ///     Returns a readable profile description that omits the API key value.
    /// </summary>
    /// <returns>A profile description without the API key value.</returns>
    public override string ToString() =>
        $"ProviderProfile {{ Version = {this.Version}, Revision = {this.Revision}, Provider = {this.Provider}, " +
        $"Connection = {this.Connection}, Model = {this.Model}, ContextWindowTokens = {this.ContextWindowTokens}, " +
        $"MaxOutputTokens = {this.MaxOutputTokens}, InputLimitTokens = {this.InputLimitTokens?.ToString() ?? "absent"}, " +
        $"Port = {this.Port?.ToString() ?? "absent"}, ApiKey = {(this.ApiKey is null ? "absent" : "redacted")} }}";
}
