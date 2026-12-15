namespace ChangeLens.Engine.AnalysisRuns.Interfaces;

/// <summary>
///     Holds the provider profile revision shared by outstanding desktop analysis runs.
/// </summary>
/// <remarks>
///     The Engine registers this service as a singleton. Every queued or running desktop analysis resolves the same
///     revision until no active work remains and a new start replaces it.
/// </remarks>
internal interface IProviderProfilePin
{
    /// <summary>Gets the pinned provider profile revision, or <see langword="null" /> when none is pinned.</summary>
    string? Revision { get; }

    /// <summary>Pins a provider profile revision.</summary>
    /// <param name="revision">The accepted revision. Cannot be null or blank.</param>
    void Pin(string revision);

    /// <summary>Pins a revision only when no revision is already pinned.</summary>
    /// <param name="revision">The accepted revision. Cannot be null or blank.</param>
    void PinIfAbsent(string revision);
}
