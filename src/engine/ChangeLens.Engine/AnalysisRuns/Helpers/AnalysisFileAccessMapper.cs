using ChangeLens.Core.Analysis.Snapshots.Constants;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.AnalysisRuns.Models;
using ChangeLens.Engine.Analysis.ReadingModel.Constants;
using ChangeLens.Engine.AnalysisRuns.Constants;
using ChangeLens.Engine.AnalysisRuns.Models;

namespace ChangeLens.Engine.AnalysisRuns.Helpers;

/// <summary>
///     Maps transport-independent run file access models to their engine protocol representation.
/// </summary>
internal static class AnalysisFileAccessMapper
{
    /// <summary>Maps one changed file to its protocol representation.</summary>
    /// <param name="file">The changed file to map. Cannot be <see langword="null" />.</param>
    /// <returns>The protocol changed file.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The change category or file kind has no approved protocol representation.</exception>
    internal static AnalysisChangedFileResult ToProtocol(RunChangedFile file) =>
        new(file.Path, file.PreviousPath, ToStatus(file.Category), file.Withheld, ToKind(file.Kind));

    /// <summary>Maps one file side to its protocol representation.</summary>
    /// <param name="content">The file side to map. Cannot be <see langword="null" />.</param>
    /// <returns>The protocol file content.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A category, side, or state has no approved protocol representation.</exception>
    internal static AnalysisFileContentResult ToProtocol(RunFileContent content) =>
        new(
            content.Path,
            content.PreviousPath,
            content.Category is { } category ? ToStatus(category) : AnalysisFileAccessConstants.UnchangedStatus,
            ToSide(content.Side),
            ToState(content.State),
            content.Text,
            content.RedactedLineCount,
            content.ChangedLines?.Select(range => new AnalysisLineRangeResult(range.StartLine, range.EndLine)).ToArray(),
            content.ExceededAnalysisBlobLimit);

    /// <summary>Replaces a file side with a text-free <c>tooLarge</c> reply.</summary>
    /// <param name="content">The protocol file content to replace. Cannot be <see langword="null" />.</param>
    /// <returns>The protocol file content without text, redactions, or changed lines.</returns>
    internal static AnalysisFileContentResult ToTooLarge(AnalysisFileContentResult content) =>
        content with { State = AnalysisFileAccessConstants.TooLargeState, Text = null, RedactedLineCount = 0, ChangedLines = null };

    /// <summary>Parses a side wire value.</summary>
    /// <param name="value">The wire value to parse. Cannot be <see langword="null" />.</param>
    /// <param name="side">The parsed side when parsing succeeds.</param>
    /// <returns><see langword="true" /> when <paramref name="value" /> names a side; otherwise, <see langword="false" />.</returns>
    internal static bool TryParseSide(string value, out RunFileSide side)
    {
        switch (value)
        {
            case ReadingModelProtocolConstants.SideBefore:
                side = RunFileSide.Before;
                return true;
            case ReadingModelProtocolConstants.SideAfter:
                side = RunFileSide.After;
                return true;
            default:
                side = default;
                return false;
        }
    }

    private static string ToSide(RunFileSide side) => side switch
    {
        RunFileSide.Before => ReadingModelProtocolConstants.SideBefore,
        RunFileSide.After => ReadingModelProtocolConstants.SideAfter,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Unapproved file side."),
    };

    private static string ToStatus(SnapshotChangeCategory category) => category switch
    {
        SnapshotChangeCategory.Added => SnapshotManifestConstants.AddedCategory,
        SnapshotChangeCategory.Modified => SnapshotManifestConstants.ModifiedCategory,
        SnapshotChangeCategory.Deleted => SnapshotManifestConstants.DeletedCategory,
        SnapshotChangeCategory.Renamed => SnapshotManifestConstants.RenamedCategory,
        SnapshotChangeCategory.TypeChanged => SnapshotManifestConstants.TypeChangedCategory,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unapproved change category."),
    };

    private static string ToKind(ChangedFileKind kind) => kind switch
    {
        ChangedFileKind.Code => AnalysisFileAccessConstants.CodeKind,
        ChangedFileKind.Test => AnalysisFileAccessConstants.TestKind,
        ChangedFileKind.Benchmark => AnalysisFileAccessConstants.BenchmarkKind,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unapproved changed file kind."),
    };

    private static string ToState(RunFileState state) => state switch
    {
        RunFileState.Available => AnalysisFileAccessConstants.AvailableState,
        RunFileState.Absent => AnalysisFileAccessConstants.AbsentState,
        RunFileState.Withheld => AnalysisFileAccessConstants.WithheldState,
        RunFileState.Binary => AnalysisFileAccessConstants.BinaryState,
        RunFileState.TooLarge => AnalysisFileAccessConstants.TooLargeState,
        RunFileState.Unavailable => AnalysisFileAccessConstants.UnavailableState,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unapproved file state."),
    };
}
