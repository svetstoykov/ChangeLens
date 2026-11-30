import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { FindingCard } from "./FindingCard";

export interface FindingListProps {
  readonly findings: readonly ReadingFinding[];
  readonly quoteIndex: ClaimQuoteIndex;
}

export function FindingList({ findings, quoteIndex }: FindingListProps) {
  return (
    <ul className="finding-list">
      {findings.map((finding) => (
        <FindingCard
          key={finding.id}
          finding={finding}
          quoteIndex={quoteIndex}
        />
      ))}
    </ul>
  );
}
