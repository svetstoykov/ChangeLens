import { useEffect, useState, type RefObject } from "react";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import type { ActionError } from "../../Actions/Models/ActionError";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { AnalysisClient } from "../../Analysis/Interfaces/AnalysisClient";
import type { AnalysisRunHistoryEntry } from "../../Analysis/Models/AnalysisRunHistoryEntry";
import { shortenTargetRef } from "../../Analysis/Components/shortenTargetRef";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import { Icon } from "../../Visuals/Components/Icon";
import { useAnalysisHistory } from "../Hooks/useAnalysisHistory";
import {
  describeRunSource,
  formatRunRequestedAt,
} from "../Services/historyRunPresentation";
import { DeleteRunDialog } from "./DeleteRunDialog";
import { HistoryRunRow } from "./HistoryRunRow";

interface HistoryDestinationProps {
  readonly repository: RepositoryDescriptor;
  readonly analysisClient: AnalysisClient;
  readonly headingRef: RefObject<HTMLHeadingElement | null>;
  readonly onOpenRun: (runId: string) => void;
  readonly onRunDeleted: (runId: string) => void;
}

export function HistoryDestination({
  repository,
  analysisClient,
  headingRef,
  onOpenRun,
  onRunDeleted,
}: HistoryDestinationProps) {
  const { state, reload, removeRun } = useAnalysisHistory(
    analysisClient,
    repository.canonicalPath,
  );
  const [pendingDelete, setPendingDelete] =
    useState<AnalysisRunHistoryEntry | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<ActionError | null>(null);

  useEffect(() => {
    headingRef.current?.focus();
  }, [headingRef]);

  async function confirmDelete(): Promise<void> {
    if (pendingDelete === null || deleting) return;
    const run = pendingDelete;
    setDeleting(true);
    setDeleteError(null);
    try {
      await analysisClient.deleteRun(run.runId);
      removeRun(run.runId);
      setPendingDelete(null);
      onRunDeleted(run.runId);
    } catch (reason: unknown) {
      setDeleteError(normalizeActionError(reason));
    } finally {
      setDeleting(false);
    }
  }

  const deleteSource =
    pendingDelete === null
      ? ""
      : describeRunSource(pendingDelete.source, repository.head);
  const deleteTarget =
    pendingDelete === null ? "" : shortenTargetRef(pendingDelete.target);

  return (
    <section className="history-destination" aria-labelledby="history-heading">
      <header className="history-page-header">
        <div className="history-page-heading">
          <p className="eyebrow">Local analysis history</p>
          <h2 id="history-heading" ref={headingRef} tabIndex={-1}>
            History
          </h2>
          <p className="history-page-subtitle">
            Every finished analysis of this repository, newest first. Open a run
            to review it or delete it from local metadata.
          </p>
        </div>
      </header>

      {state.status === "loading" ? (
        <p className="history-state" aria-live="polite">
          <Icon name="refresh" />
          Loading analyses…
        </p>
      ) : null}

      {state.status === "failed" ? (
        <ActionAlert error={state.error}>
          <button type="button" onClick={reload}>
            Retry loading analyses
          </button>
        </ActionAlert>
      ) : null}

      {state.status === "loaded" && state.runs.length === 0 ? (
        <section className="history-empty-state">
          <Icon name="history" />
          <h3>No analyses yet for this repository</h3>
          <p>Run an analysis from Setup to see it here.</p>
        </section>
      ) : null}

      {state.status === "loaded" && state.runs.length > 0 ? (
        <ul className="history-run-list">
          {state.runs.map((entry) => (
            <HistoryRunRow
              key={entry.runId}
              entry={entry}
              head={repository.head}
              onOpen={(run) => onOpenRun(run.runId)}
              onDelete={(run) => {
                setDeleteError(null);
                setPendingDelete(run);
              }}
            />
          ))}
        </ul>
      ) : null}

      {pendingDelete !== null ? (
        <DeleteRunDialog
          dateLabel={formatRunRequestedAt(pendingDelete.requestedAt)}
          comparisonLabel={`${deleteSource} → ${deleteTarget}`}
          busy={deleting}
          error={deleteError}
          fallbackFocusRef={headingRef}
          onConfirm={() => void confirmDelete()}
          onCancel={() => {
            if (!deleting) {
              setDeleteError(null);
              setPendingDelete(null);
            }
          }}
        />
      ) : null}
    </section>
  );
}
