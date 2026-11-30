using ChangeLens.Core.Git.Interfaces;
using ChangeLens.Core.Git.Models;
using ChangeLens.Core.Results.Models;
using ChangeLens.Infrastructure.Git.Services;

namespace ChangeLens.Infrastructure.IntegrationTests.AnalysisRuns.Support;

/// <summary>
///     Runs real Git commands while recording each command's arguments.
/// </summary>
internal sealed class RecordingGitBinaryCommandRunner : IGitBinaryCommandRunner
{
    private readonly GitCliCommandRunner _inner = new();

    /// <summary>Gets the recorded command argument lists, one string per command.</summary>
    internal List<string> Commands { get; } = [];

    /// <inheritdoc />
    public Task<Result<GitBinaryCommandOutput>> RunBinaryAsync(GitCommand command, CancellationToken cancellationToken)
    {
        this.Commands.Add(string.Join(' ', command.Arguments));
        return this._inner.RunBinaryAsync(command, cancellationToken);
    }
}
