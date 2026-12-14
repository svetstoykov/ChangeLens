using System.Text.Json;
using ChangeLens.Core.AnalysisRuns.Models;

namespace ChangeLens.Core.AnalysisRuns.Helpers;

/// <summary>
///     Counts published findings by severity from a stored reading model.
/// </summary>
public static class AnalysisReadingModelFindingCountReader
{
    private const string FindingsProperty = "findings";
    private const string SeverityProperty = "severity";
    private const string CriticalSeverity = "critical";
    private const string WarningSeverity = "warning";
    private const string InfoSeverity = "info";
    private const string QuestionSeverity = "question";

    /// <summary>
    ///     Counts the findings in one stored reading model.
    /// </summary>
    /// <param name="readingModelJson">
    ///     The stored reading-model JSON, or <see langword="null" /> when the run published no reading model.
    /// </param>
    /// <returns>
    ///     The severity counts, or <see langword="null" /> when no reading model is stored or the stored document is not
    ///     readable JSON.
    /// </returns>
    public static AnalysisRunFindingCounts? Count(string? readingModelJson)
    {
        if (readingModelJson is null)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(readingModelJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var critical = 0;
            var warning = 0;
            var question = 0;
            if (!document.RootElement.TryGetProperty(FindingsProperty, out var findings) ||
                findings.ValueKind != JsonValueKind.Array)
            {
                return new AnalysisRunFindingCounts(critical, warning, question);
            }

            foreach (var finding in findings.EnumerateArray())
            {
                if (finding.ValueKind != JsonValueKind.Object ||
                    !finding.TryGetProperty(SeverityProperty, out var severity) ||
                    severity.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                switch (severity.GetString())
                {
                    case CriticalSeverity:
                        critical++;
                        break;
                    case WarningSeverity:
                        warning++;
                        break;
                    case InfoSeverity:
                    case QuestionSeverity:
                        question++;
                        break;
                }
            }

            return new AnalysisRunFindingCounts(critical, warning, question);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
