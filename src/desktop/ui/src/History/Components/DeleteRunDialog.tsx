import { useEffect, useRef, type RefObject } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import { Icon } from "../../Visuals/Components/Icon";

interface DeleteRunDialogProps {
  readonly dateLabel: string;
  readonly comparisonLabel: string;
  readonly busy: boolean;
  readonly error: ActionError | null;
  readonly fallbackFocusRef: RefObject<HTMLElement | null>;
  readonly onConfirm: () => void;
  readonly onCancel: () => void;
}

export function DeleteRunDialog({
  dateLabel,
  comparisonLabel,
  busy,
  error,
  fallbackFocusRef,
  onConfirm,
  onCancel,
}: DeleteRunDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const cancelButtonRef = useRef<HTMLButtonElement>(null);
  const previouslyFocusedElementRef = useRef<HTMLElement | null>(null);

  useEffect(() => {
    const dialog = dialogRef.current;
    const fallbackFocus = fallbackFocusRef.current;
    previouslyFocusedElementRef.current =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null;
    if (dialog && !dialog.open) {
      dialog.showModal();
    }
    cancelButtonRef.current?.focus();
    return () => {
      if (dialog?.open) {
        dialog.close();
      }
      const previous = previouslyFocusedElementRef.current;
      if (
        previous?.isConnected &&
        !(previous instanceof HTMLButtonElement && previous.disabled)
      ) {
        previous.focus();
      } else {
        fallbackFocus?.focus();
      }
    };
  }, [fallbackFocusRef]);

  return (
    <dialog
      className="repository-picker delete-run-dialog"
      ref={dialogRef}
      aria-labelledby="delete-run-heading"
      aria-describedby="delete-run-description"
      aria-modal="true"
      onCancel={(event) => {
        event.preventDefault();
        if (!busy) {
          onCancel();
        }
      }}
    >
      <div className="repository-picker-hero">
        <span className="picker-illustration remove-repository-illustration">
          <Icon name="warning" />
        </span>
        <div>
          <p className="eyebrow">Local analysis history</p>
          <h2 id="delete-run-heading">Delete this analysis run?</h2>
          <p id="delete-run-description">
            ChangeLens will delete the stored analysis and its findings from
            local history. Repository files will not be changed.
          </p>
        </div>
      </div>
      <div className="delete-run-target">
        <span>{dateLabel}</span>
        <code title={comparisonLabel}>{comparisonLabel}</code>
      </div>
      {error !== null ? <ActionAlert error={error} /> : null}
      <footer className="repository-picker-actions">
        <button
          ref={cancelButtonRef}
          className="secondary-button"
          type="button"
          disabled={busy}
          onClick={onCancel}
        >
          Cancel
        </button>
        <button
          className="primary-button"
          type="button"
          disabled={busy}
          onClick={onConfirm}
        >
          <Icon name={busy ? "refresh" : "warning"} />
          {busy ? "Deleting…" : "Delete run"}
        </button>
      </footer>
    </dialog>
  );
}
