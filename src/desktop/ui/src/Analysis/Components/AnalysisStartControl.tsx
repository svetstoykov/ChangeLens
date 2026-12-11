import type { RefObject } from "react";
import { Icon } from "../../Visuals/Components/Icon";

const changeContextLimit = 8192;

export interface AnalysisStartControlProps {
  readonly headingRef?: RefObject<HTMLLabelElement | null>;
  readonly value: string;
  readonly disabled: boolean;
  readonly onChange: (value: string) => void;
}

export function AnalysisStartControl({
  headingRef,
  value,
  disabled,
  onChange,
}: AnalysisStartControlProps) {
  return (
    <section
      className="change-context-panel"
      aria-labelledby="analysis-start-heading"
    >
      <header className="change-context-header">
        <label
          id="analysis-start-heading"
          ref={headingRef}
          tabIndex={-1}
          className="eyebrow change-context-kicker"
          htmlFor="analysis-change-context"
        >
          Change context · optional
        </label>
        <p className="change-context-subtitle">
          Add task intent, acceptance criteria, or constraints to keep with this
          run.
        </p>
      </header>
      <textarea
        id="analysis-change-context"
        name="changeContext"
        value={value}
        disabled={disabled}
        maxLength={changeContextLimit}
        rows={4}
        placeholder="Example: tighten token validation without changing public HTTP status codes."
        onChange={(event) => onChange(event.target.value)}
      />
      <p className="field-help">
        <Icon name="shield" />
        <span>
          Stored locally with this run. Only filtered evidence and this context
          are sent to your configured AI provider.
        </span>
      </p>
    </section>
  );
}
