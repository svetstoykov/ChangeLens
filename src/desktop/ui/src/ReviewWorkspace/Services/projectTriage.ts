import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { ClaimQuote } from "../Models/ClaimQuote";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { TriageFinding } from "../Models/TriageFinding";
import { sortBySeverity } from "./groupFindingsByArea";

const acrossTheChangeLabel = "Across the change";

/** Lists every finding, most severe first, with its area, primary cited location, and the destination that shows it. */
export function projectTriage(
  model: ReadingModel,
  quoteIndex: ClaimQuoteIndex,
): readonly TriageFinding[] {
  const areaTitles = new Map(model.areas.map((area) => [area.id, area.title]));
  return sortBySeverity(model.findings).map((finding) => {
    const areaTitle =
      finding.areaId === null ? undefined : areaTitles.get(finding.areaId);
    const quotes = quoteIndex.get(`${findingClaimIdPrefix}${finding.id}`);
    const primary =
      quotes?.find((quote) =>
        quote.citation.focus.some(
          (range) => range.nodeId === quote.citation.nodeId,
        ),
      ) ?? quotes?.[0];
    const location =
      primary === undefined
        ? null
        : `${primary.citation.path}:${primaryLine(primary)}`;
    return {
      id: finding.id,
      severity: finding.severity,
      title: finding.title,
      areaLabel: areaTitle ?? acrossTheChangeLabel,
      location,
      destination:
        finding.areaId !== null && areaTitle !== undefined
          ? { kind: "area", areaId: finding.areaId }
          : { kind: "acrossTheChange" },
    };
  });
}

function primaryLine(quote: ClaimQuote): number {
  const { citation } = quote;
  const focused = citation.focus.find(
    (range) => range.nodeId === citation.nodeId,
  );
  return focused?.startLine ?? citation.startLine;
}
