import { useState } from "react";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { ExplanationEntry } from "../Models/ExplanationEntry";
import { explanationEntryAnchorId } from "../Services/explanationEntryAnchorId";
import { isSameEvidenceFocus } from "../Services/isSameEvidenceFocus";

const collapsedChipLimit = 4;

export interface ExplanationEntryItemProps {
  readonly entry: ExplanationEntry;
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
}

function numberGlyph(number: number): string {
  if (number >= 1 && number <= 20) {
    return String.fromCodePoint(0x2460 + number - 1);
  }
  return `${number}.`;
}

export function ExplanationEntryItem({
  entry,
  focus,
  onFocus,
}: ExplanationEntryItemProps) {
  const [chipsExpanded, setChipsExpanded] = useState(false);
  const selected = isSameEvidenceFocus(focus, entry.focus);
  const chipSelected = entry.chips.some((chip) =>
    isSameEvidenceFocus(focus, chip.focus),
  );
  const hasOverflow = entry.chips.length > collapsedChipLimit;
  const activeOverflowChip =
    hasOverflow &&
    entry.chips
      .slice(collapsedChipLimit)
      .some((chip) => isSameEvidenceFocus(focus, chip.focus));
  const showAllChips = chipsExpanded || !hasOverflow || activeOverflowChip;
  const visibleChips = showAllChips
    ? entry.chips
    : entry.chips.slice(0, collapsedChipLimit);
  const hiddenCount = entry.chips.length - visibleChips.length;

  return (
    <li
      id={explanationEntryAnchorId(entry.key)}
      className="explanation-entry"
      data-selected={selected || chipSelected}
      tabIndex={-1}
    >
      <span
        className="explanation-entry-number tabular-nums"
        aria-hidden="true"
      >
        {numberGlyph(entry.number)}
      </span>
      <div className="explanation-entry-body">
        <button
          type="button"
          className="explanation-entry-select"
          aria-label={`Claim ${entry.number}: ${entry.text}`}
          aria-pressed={selected}
          onClick={() => onFocus(entry.focus)}
        >
          {entry.text}
        </button>
        {entry.detail === null ? null : (
          <p className="explanation-entry-detail">{entry.detail}</p>
        )}
        <div className="explanation-entry-meta">
          {entry.trustLabel === "notVerified" ? (
            <span className="trust-label" data-trust="notVerified">
              Not verified
            </span>
          ) : entry.trustLabel === "verified" ? (
            <span
              className="trust-label"
              data-trust="verified"
              role="img"
              aria-label="Verified"
              title="Verified"
            >
              ✓
            </span>
          ) : null}
          {visibleChips.length === 0 ? null : (
            <ul className="evidence-chips">
              {visibleChips.map((chip) => {
                const isChipActive = isSameEvidenceFocus(focus, chip.focus);
                return (
                  <li key={chip.key}>
                    <button
                      type="button"
                      className="evidence-chip tabular-nums"
                      title={chip.title}
                      aria-label={chip.title}
                      aria-pressed={isChipActive}
                      onClick={() => onFocus(chip.focus)}
                    >
                      <span className="evidence-chip-name">
                        {chip.fileName}
                      </span>
                      <span className="evidence-chip-line">:{chip.line}</span>
                    </button>
                  </li>
                );
              })}
              {hasOverflow && !activeOverflowChip ? (
                <li>
                  <button
                    type="button"
                    className="evidence-chip-overflow tabular-nums"
                    aria-expanded={chipsExpanded}
                    onClick={() => setChipsExpanded((expanded) => !expanded)}
                  >
                    {chipsExpanded ? "Fewer" : `+${hiddenCount}`}
                  </button>
                </li>
              ) : null}
            </ul>
          )}
        </div>
      </div>
    </li>
  );
}
