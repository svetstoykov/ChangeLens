import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import { reviewAcrossTheChangeAnchorId } from "../Constants/reviewAnchors";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { ClaimQuote } from "../Models/ClaimQuote";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { TriageFinding } from "../Models/TriageFinding";
import { areaAnchorId } from "./areaAnchorId";
import { sortBySeverity } from "./groupFindingsByArea";

const acrossTheChangeLabel = "Across the change";

/** Lists every finding, most severe first, with its area, primary cited location, and jump target. */
export function projectTriage(
  model: ReadingModel,
  quoteIndex: ClaimQuoteIndex,
): readonly TriageFinding[] {
  const areaTitles = new Map(model.areas.map((area) => [area.id, area.title]));
  return sortBySeverity(model.findings).map((finding) => {
    const areaTitle =
      finding.areaId === null ? undefined : areaTitles.get(finding.areaId);
    const primary = quoteIndex.get(`${findingClaimIdPrefix}${finding.id}`)?.[0];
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
      anchorId:
        finding.areaId !== null && areaTitle !== undefined
          ? areaAnchorId(finding.areaId)
          : reviewAcrossTheChangeAnchorId,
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
