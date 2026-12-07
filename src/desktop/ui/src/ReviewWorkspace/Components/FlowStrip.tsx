import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { FlowChip } from "../Models/FlowChip";
import { isSameEvidenceFocus } from "../Services/isSameEvidenceFocus";

export interface FlowStripProps {
  readonly chips: readonly FlowChip[];
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
}

export function FlowStrip({ chips, focus, onFocus }: FlowStripProps) {
  return (
    <ul className="flow-strip" aria-label="Flow">
      {chips.map((chip, index) => {
        const pressed = isSameEvidenceFocus(focus, chip.focus);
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
              title={
                chip.endpoints === null
                  ? chip.label
                  : `${chip.label} (${chip.endpoints})`
              }
              aria-pressed={pressed}
              onClick={() => onFocus(pressed ? { kind: "all" } : chip.focus)}
            >
              <span className="flow-chip-label">{chip.label}</span>
              {chip.symbolLabel === null ? null : (
                <span className="flow-chip-symbol">{chip.symbolLabel}</span>
              )}
              {chip.endpoints === null ? null : (
                <span className="flow-chip-endpoints">{chip.endpoints}</span>
              )}
            </button>
          </li>
        );
      })}
    </ul>
  );
}
