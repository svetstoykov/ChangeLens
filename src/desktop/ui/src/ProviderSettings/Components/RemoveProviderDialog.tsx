import { useEffect, useRef, type KeyboardEvent, type RefObject } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import type { ProviderTestFailureCopy } from "../Services/describeProviderTestFailure";
import { Icon } from "../../Visuals/Components/Icon";

const focusableSelector =
  'button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])';

interface RemoveProviderDialogProps {
  readonly busy: boolean;
  readonly error: ActionError | null;
  readonly failure: ProviderTestFailureCopy | null;
  readonly readRetrying: boolean;
  readonly fallbackFocusRef: RefObject<HTMLElement | null>;
  readonly onConfirm: () => void;
  readonly onRetryRead: () => void;
  readonly onCancel: () => void;
}

export function RemoveProviderDialog({
  busy,
  error,
  failure,
  readRetrying,
  fallbackFocusRef,
  onConfirm,
  onRetryRead,
  onCancel,
}: RemoveProviderDialogProps) {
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
      if (previous?.isConnected) {
        previous.focus();
      } else {
        fallbackFocus?.focus();
      }
    };
  }, [fallbackFocusRef]);

  function handleDialogKeyDown(event: KeyboardEvent<HTMLDialogElement>): void {
    if (event.key !== "Tab") return;
    const dialog = event.currentTarget;
    const focusable = Array.from(
      dialog.querySelectorAll<HTMLElement>(focusableSelector),
    ).filter((element) => element.getClientRects().length > 0);
    if (focusable.length === 0) return;
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (first === undefined || last === undefined) return;
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  }

  return (
    <dialog
      className="repository-picker remove-repository-dialog"
      ref={dialogRef}
      aria-labelledby="remove-provider-heading"
      aria-describedby="remove-provider-description"
      aria-modal="true"
      onCancel={(event) => {
        event.preventDefault();
        if (!busy && !readRetrying) {
          onCancel();
        }
      }}
      onKeyDown={handleDialogKeyDown}
    >
      <div className="repository-picker-hero">
        <span className="picker-illustration remove-repository-illustration">
          <Icon name="warning" />
        </span>
        <div>
          <p className="eyebrow">AI provider</p>
          <h2 id="remove-provider-heading">
            Remove this connection and its saved settings?
          </h2>
          <p id="remove-provider-description">
            Existing analyses will stay available. Removing does not revoke the
            key at the provider.
          </p>
        </div>
      </div>
      {failure !== null ? (
        <div className="provider-dialog-error" role="alert">
          <Icon name="alertOctagon" />
          <div>
            <strong>{failure.title}</strong>
            <p>{failure.message}</p>
          </div>
        </div>
      ) : null}
      {error !== null ? (
        <div className="provider-dialog-error" role="alert">
          <Icon name="alertOctagon" />
          <div>
            <strong>The change could not be confirmed</strong>
            <p>
              ChangeLens could not read the saved provider settings after the
              reply was lost. Retry the check; it does not remove anything
              again.
            </p>
            <button
              className="secondary-button"
              type="button"
              disabled={readRetrying}
              onClick={onRetryRead}
            >
              {readRetrying ? "Checking…" : "Retry check"}
            </button>
          </div>
        </div>
      ) : null}
      <footer className="repository-picker-actions">
        <button
          ref={cancelButtonRef}
          className="secondary-button"
          type="button"
          disabled={busy || readRetrying}
          onClick={onCancel}
        >
          Cancel
        </button>
        <button
          className="primary-button"
          type="button"
          disabled={busy || readRetrying || error !== null}
          onClick={onConfirm}
        >
          <Icon name={busy ? "refresh" : "warning"} />
          {busy ? "Removing…" : "Remove provider"}
        </button>
      </footer>
    </dialog>
  );
}
