import type { ActionError } from "./Actions/Models/ActionError";
import { presentActionError } from "./Actions/Services/presentActionError";
import { repositoryErrorTitles } from "./Repositories/Constants/repositoryErrorTitles";
import { Icon } from "./Visuals/Components/Icon";

interface StartupFailureProps {
  readonly error: ActionError;
  readonly localStateUnavailable: boolean;
  readonly focusRetry: boolean;
  readonly onRetry: () => void;
}

export function StartupFailure({
  error,
  localStateUnavailable,
  focusRetry,
  onRetry,
}: StartupFailureProps) {
  const presentation = presentActionError(error, repositoryErrorTitles);
  return (
    <section className="application-state">
      <span className="state-illustration">
        <Icon name="alertOctagon" />
      </span>
      <p className="eyebrow">
        {localStateUnavailable
          ? "Local state unavailable"
          : "Connection problem"}
      </p>
      <h2>{presentation.title}</h2>
      <div className="state-error-message" role="alert">
        <ul>
          {presentation.entries.map((entry, index) => (
            <li key={`${entry.code}-${index}`}>{entry.message}</li>
          ))}
        </ul>
      </div>
      <button
        className="primary-button"
        type="button"
        autoFocus={focusRetry}
        onClick={onRetry}
      >
        <Icon name="refresh" />
        Retry
      </button>
    </section>
  );
}
