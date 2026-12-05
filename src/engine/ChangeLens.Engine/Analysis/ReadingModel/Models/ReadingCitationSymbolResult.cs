namespace ChangeLens.Engine.Analysis.ReadingModel.Models;

/// <summary>
///     Represents the protocol projection of the enclosing symbol resolved for one citation.
/// </summary>
/// <param name="ClaimId">The stable claim identifier.</param>
/// <param name="NodeId">The evidence node identifier.</param>
/// <param name="Name">The normalized declaration name.</param>
/// <param name="ContainerName">The enclosing type or module name, or <see langword="null" />.</param>
/// <param name="Kind">The language-neutral symbol kind wire value.</param>
/// <param name="StartLine">The first source line, 1-based.</param>
/// <param name="EndLine">The last source line, 1-based.</param>
internal sealed record ReadingCitationSymbolResult(
    string ClaimId,
    string NodeId,
    string Name,
    string? ContainerName,
    string Kind,
    int StartLine,
    int EndLine);
