using ChangeLens.Engine.AnalysisRuns.Interfaces;

namespace ChangeLens.Engine.AnalysisRuns.Services;

/// <summary>
///     Holds the provider profile revision shared by outstanding desktop analysis runs.
/// </summary>
/// <remarks>
///     The Engine registers this service as a singleton and guards the revision with a lock.
/// </remarks>
internal sealed class ProviderProfilePin : IProviderProfilePin
{
    private readonly object _gate = new();
    private string? _revision;

    /// <inheritdoc />
    public string? Revision
    {
        get
        {
            lock (this._gate)
            {
                return this._revision;
            }
        }
    }

    /// <inheritdoc />
    public void Pin(string revision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        lock (this._gate)
        {
            this._revision = revision;
        }
    }

    /// <inheritdoc />
    public void PinIfAbsent(string revision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        lock (this._gate)
        {
            this._revision ??= revision;
        }
    }
}
