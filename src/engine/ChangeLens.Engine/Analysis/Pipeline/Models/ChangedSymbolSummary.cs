namespace ChangeLens.Engine.Analysis.Pipeline.Models;

/// <summary>
///     Represents the changed declarations parsed during the evidence-collection step.
/// </summary>
/// <param name="Count">The number of declarations parsed across supported changed files.</param>
/// <param name="Detail">The concise changed-file and language summary. Cannot be <see langword="null" />.</param>
internal sealed record ChangedSymbolSummary(
    int Count,
    string Detail);
