using System.Text.Json.Serialization;

namespace ChangeLens.Engine.AnalysisRuns.Models;

/// <summary>
///     Represents the tagged last-completed-run lookup union in the engine protocol.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "state")]
[JsonDerivedType(typeof(NoneAnalysisGetLastResult), "none")]
[JsonDerivedType(typeof(FoundAnalysisGetLastResult), "found")]
internal abstract record AnalysisGetLastResult;
