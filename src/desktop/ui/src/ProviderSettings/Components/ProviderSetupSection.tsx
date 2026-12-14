import { useRef, useState } from "react";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { ActionError } from "../../Actions/Models/ActionError";
import { Icon } from "../../Visuals/Components/Icon";
import { providerLabel } from "../Constants/providerCatalog";
import {
  isProviderSettingsErrorCode,
  providerSettingsErrorCodes,
} from "../Constants/providerSettingsErrorCodes";
import type { ProviderSettingsClient } from "../Interfaces/ProviderSettingsClient";
import type { ProviderSettingsViewState } from "../Models/ProviderSettingsViewState";
import type { ProviderSettingsController } from "../Hooks/useProviderSettings";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import {
  describeProviderTestFailure,
  type ProviderTestFailureCopy,
} from "../Services/describeProviderTestFailure";
import { reconcileRemoveReply } from "../Services/providerSettingsReconciliation";
import { ProviderSettingsDialog } from "./ProviderSettingsDialog";
import { RemoveProviderDialog } from "./RemoveProviderDialog";

interface ProviderSetupSectionProps {
  readonly client: ProviderSettingsClient;
  readonly controller: ProviderSettingsController;
  readonly editingBlocked: boolean;
  readonly announcement: string | null;
  readonly onAnnouncementChange: (message: string | null) => void;
  readonly layout: "entry" | "setup";
}

interface OpenDialog {
  readonly initialProfile: ProviderProfileSummary | null;
  readonly expectedRevision: string | null;
}

const savedAnnouncement =
  "Connection and JSON response verified. Model limits are based on your entries.";

const removedAnnouncement =
  "Provider removed. Existing analyses stay available.";

const unconfirmedRemoveMessage =
  "The provider removal could not be confirmed. Setup shows the saved provider settings as they are now.";

export function ProviderSetupSection({
  client,
  controller,
  editingBlocked,
  announcement,
  onAnnouncementChange,
  layout,
}: ProviderSetupSectionProps) {
  const { state } = controller;
  const sectionRef = useRef<HTMLElement>(null);
  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const [rowNotice, setRowNotice] = useState<string | null>(null);
  const [removeOpen, setRemoveOpen] = useState(false);
  const [removeBusy, setRemoveBusy] = useState(false);
  const [removeFailure, setRemoveFailure] =
    useState<ProviderTestFailureCopy | null>(null);
  const [removeReadFailure, setRemoveReadFailure] =
    useState<ActionError | null>(null);
  const [removeReadRetrying, setRemoveReadRetrying] = useState(false);

  function openSetup(): void {
    onAnnouncementChange(null);
    setRowNotice(null);
    setDialog({ initialProfile: null, expectedRevision: null });
  }

  function openEdit(profile: ProviderProfileSummary): void {
    onAnnouncementChange(null);
    setRowNotice(null);
    setDialog({
      initialProfile: profile,
      expectedRevision: profile.revision,
    });
  }

  function openReplace(recoveryRevision: string): void {
    onAnnouncementChange(null);
    setRowNotice(null);
    setDialog({
      initialProfile: null,
      expectedRevision: recoveryRevision,
    });
  }

  function openRemove(): void {
    onAnnouncementChange(null);
    setRowNotice(null);
    setRemoveFailure(null);
    setRemoveReadFailure(null);
    setRemoveOpen(true);
  }

  function currentRevision(): string | null {
    if (state.status === "configured") return state.profile.revision;
    if (state.status === "unreadable") return state.recoveryRevision;
    return null;
  }

  async function confirmRemove(): Promise<void> {
    const revision = currentRevision();
    if (revision === null || removeBusy) return;
    setRemoveBusy(true);
    setRemoveFailure(null);
    setRemoveReadFailure(null);
    try {
      await client.removeProvider(revision);
      setRemoveOpen(false);
      controller.applyRemoved();
      onAnnouncementChange(removedAnnouncement);
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      const code = error.errors[0]?.code;
      if (isProviderSettingsErrorCode(code)) {
        setRemoveFailure(describeRemoveFailure(code));
        if (code === providerSettingsErrorCodes.staleRevision) {
          void controller.reload();
        }
        return;
      }
      await resolveLostRemoveReply();
    } finally {
      setRemoveBusy(false);
    }
  }

  async function resolveLostRemoveReply(): Promise<void> {
    setRemoveReadRetrying(true);
    try {
      const reconciliation = await reconcileRemoveReply(client);
      if (reconciliation.kind === "removed") {
        setRemoveOpen(false);
        controller.applyRemoved();
        onAnnouncementChange(removedAnnouncement);
        return;
      }
      setRemoveOpen(false);
      controller.applyViewState(reconciliation.state);
      setRowNotice(unconfirmedRemoveMessage);
    } catch (reason: unknown) {
      setRemoveReadFailure(normalizeActionError(reason));
    } finally {
      setRemoveReadRetrying(false);
    }
  }

  async function retryRemoveRead(): Promise<void> {
    setRemoveReadFailure(null);
    await resolveLostRemoveReply();
  }

  function handleSaved(profile: ProviderProfileSummary): void {
    controller.applyProfile(profile);
    setDialog(null);
    onAnnouncementChange(savedAnnouncement);
  }

  function handleUnconfirmed(
    next: ProviderSettingsViewState,
    message: string,
  ): void {
    controller.applyViewState(next);
    setDialog(null);
    setRowNotice(message);
  }

  const actionsDisabled = editingBlocked || removeBusy;

  const summary = describeSummary(state);

  return (
    <section
      ref={sectionRef}
      tabIndex={-1}
      className={
        layout === "setup"
          ? "provider-setup provider-setup-setup"
          : "provider-setup provider-setup-entry"
      }
      aria-label="AI provider"
    >
      <div className="provider-setup-row">
        <div className="provider-setup-copy">
          <p className="eyebrow">AI provider</p>
          {summary}
          {rowNotice !== null ? (
            <p className="provider-row-notice" role="status">
              <Icon name="warning" />
              <span>{rowNotice}</span>
            </p>
          ) : null}
          {editingBlocked ? (
            <p className="provider-field-hint">
              Analysis in progress. Provider settings can be edited when the
              analysis finishes.
            </p>
          ) : null}
          {announcement !== null ? (
            <p className="provider-announcement" role="status">
              <Icon name="check" />
              <span>{announcement}</span>
            </p>
          ) : null}
        </div>

        <div className="provider-setup-actions">
          {state.status === "absent" ? (
            <button
              className="primary-button"
              type="button"
              disabled={actionsDisabled}
              onClick={openSetup}
            >
              <Icon name="sliders" />
              Set up provider
            </button>
          ) : null}
          {state.status === "configured" ? (
            <>
              <button
                className="secondary-button"
                type="button"
                disabled={actionsDisabled}
                onClick={() => openEdit(state.profile)}
              >
                <Icon name="sliders" />
                Edit
              </button>
              <button
                className="ghost-button"
                type="button"
                disabled={actionsDisabled}
                onClick={openRemove}
              >
                Remove provider
              </button>
            </>
          ) : null}
          {state.status === "unreadable" ? (
            <>
              <button
                className="primary-button"
                type="button"
                disabled={actionsDisabled}
                onClick={() => openReplace(state.recoveryRevision)}
              >
                <Icon name="sliders" />
                Replace settings
              </button>
              <button
                className="ghost-button"
                type="button"
                disabled={actionsDisabled}
                onClick={openRemove}
              >
                Remove provider
              </button>
            </>
          ) : null}
          {state.status === "storageFailed" ? (
            <button
              className="secondary-button"
              type="button"
              disabled={actionsDisabled}
              onClick={() => void controller.reload()}
            >
              <Icon name="refresh" />
              Retry
            </button>
          ) : null}
        </div>
      </div>

      {dialog !== null ? (
        <ProviderSettingsDialog
          client={client}
          initialProfile={dialog.initialProfile}
          expectedRevision={dialog.expectedRevision}
          fallbackFocusRef={sectionRef}
          onSaved={handleSaved}
          onStaleRevision={() => void controller.reload()}
          onUnconfirmed={handleUnconfirmed}
          onCancel={() => setDialog(null)}
        />
      ) : null}

      {removeOpen ? (
        <RemoveProviderDialog
          busy={removeBusy}
          error={removeReadFailure}
          failure={removeFailure}
          readRetrying={removeReadRetrying}
          fallbackFocusRef={sectionRef}
          onConfirm={() => void confirmRemove()}
          onRetryRead={() => void retryRemoveRead()}
          onCancel={() => {
            if (!removeBusy && !removeReadRetrying) {
              setRemoveOpen(false);
            }
          }}
        />
      ) : null}
    </section>
  );
}

function describeRemoveFailure(code: string): ProviderTestFailureCopy {
  if (code === providerSettingsErrorCodes.storageFailed) {
    return {
      title: "Provider settings could not be removed",
      message:
        "The saved settings could not be removed. Try again in a moment.",
    };
  }
  return describeProviderTestFailure(code);
}

function describeSummary(state: ProviderSettingsViewState) {
  switch (state.status) {
    case "loading":
      return (
        <p className="provider-summary-empty" role="status">
          Loading provider settings…
        </p>
      );
    case "absent":
      return (
        <p className="provider-summary-empty">
          Choose a provider to start analysis
        </p>
      );
    case "configured":
      return (
        <>
          <p className="provider-summary-title">
            <strong>{providerLabel(state.profile.provider)}</strong>
            <span className="provider-summary-separator" aria-hidden="true">
              ·
            </span>
            <code>{state.profile.model}</code>
          </p>
          <p className="provider-summary-destination">
            <span>Destination</span>
            <code title={state.profile.destination}>
              {state.profile.destination}
            </code>
          </p>
        </>
      );
    case "unreadable":
      return (
        <>
          <p className="provider-summary-empty">
            The saved provider settings cannot be read.
          </p>
          <p className="provider-field-hint">
            Replace them to choose a provider again, or remove them.
          </p>
        </>
      );
    case "storageFailed":
      return (
        <>
          <p className="provider-summary-empty">
            Provider settings could not be read
          </p>
          <p className="provider-field-hint">
            Retry loading the saved settings before starting an analysis.
          </p>
        </>
      );
  }
}
