import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { FlowChip } from "../Models/FlowChip";
import { isSameEvidenceFocus } from "../Services/isSameEvidenceFocus";

export interface FlowStripProps {
  readonly chips: readonly FlowChip[];
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
}

function formatRelationKind(kind: string): string {
  return kind.replace(/[-_]+/g, " ").trim();
}

function describeChipText(chip: FlowChip): {
  readonly primary: string;
  readonly secondary: string | null;
  readonly tooltip: string;
} {
  if (chip.endpoints !== null) {
    const relation = formatRelationKind(chip.label);
    const arrowLabel = `${chip.endpoints.from} → ${chip.endpoints.to}`;
    return {
      primary: arrowLabel,
      secondary: chip.symbolLabel,
      tooltip: `${relation}: ${arrowLabel}${chip.symbolLabel ? ` (${chip.symbolLabel})` : ""}`,
    };
  }
  if (chip.symbolLabel !== null) {
    return {
      primary: chip.symbolLabel,
      secondary: null,
      tooltip: `${chip.symbolLabel} — ${chip.label}`,
    };
  }
  return {
    primary: chip.label,
    secondary: null,
    tooltip: chip.label,
  };
}

export function FlowStrip({ chips, focus, onFocus }: FlowStripProps) {
  return (
    <div className="flow-strip-container">
      <ol className="flow-strip" aria-label="Flow steps">
        {chips.map((chip, index) => {
          const pressed = isSameEvidenceFocus(focus, chip.focus);
          const display = describeChipText(chip);
          return (
            <li key={chip.key} className="flow-strip-step">
              {index === 0 ? null : (
                <span className="flow-strip-arrow" aria-hidden="true">
                  →
                </span>
              )}
              <button
                type="button"
                className="flow-chip"
                title={display.tooltip}
                aria-pressed={pressed}
                onClick={() => onFocus(pressed ? { kind: "all" } : chip.focus)}
              >
                <span className="flow-chip-index tabular-nums">
                  {index + 1}.
                </span>
                <span className="flow-chip-primary">{display.primary}</span>
                {display.secondary === null ? null : (
                  <span className="flow-chip-symbol">{display.secondary}</span>
                )}
              </button>
            </li>
          );
        })}
      </ol>
    </div>
  );
}
