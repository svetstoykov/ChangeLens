namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of one AST-confirmed test case.
/// </summary>
/// <param name="Name">The declared test name.</param>
/// <param name="Line">The declaration name line, 1-based.</param>
internal sealed record ReadingRelatedTestCaseResult(
    string Name,
    int Line);
