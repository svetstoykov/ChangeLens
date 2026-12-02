import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { FlowChip } from "../Models/FlowChip";
import { FlowStrip } from "./FlowStrip";

export interface DestinationHeaderProps {
  readonly context: string;
  readonly title: string;
  readonly summary: string | null;
  readonly chips: readonly FlowChip[];
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
}

export function DestinationHeader({
  context,
  title,
  summary,
  chips,
  focus,
  onFocus,
}: DestinationHeaderProps) {
  return (
    <header className="destination-header">
      <p className="eyebrow">{context}</p>
      <h3 id={reviewDestinationHeadingId} tabIndex={-1}>
        {title}
      </h3>
      {summary === null ? null : (
        <p className="destination-summary">{summary}</p>
      )}
      {chips.length === 0 ? null : (
        <FlowStrip chips={chips} focus={focus} onFocus={onFocus} />
      )}
    </header>
  );
}
