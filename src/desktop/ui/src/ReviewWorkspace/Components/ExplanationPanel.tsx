import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { RailFile } from "../Models/RailFile";
import type { UnexplainedOmission } from "../Models/UnexplainedOmission";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import { Icon } from "../../Visuals/Components/Icon";
import { ExplanationEntryItem } from "./ExplanationEntryItem";
import { FindingCard } from "./FindingCard";

export interface ExplanationPanelProps {
  readonly destination: WorkspaceDestination;
  readonly content: DestinationContent;
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
  readonly selectedFile: RailFile | null;
  readonly onClose?: () => void;
}

function describeOmissionCounts(omission: UnexplainedOmission): string {
  if (omission.hasUnsampledFiles) {
    return `${omission.totalCount} total, ${omission.resolvedSampleCount} with paths`;
  }
  return `${omission.totalCount} ${
    omission.totalCount === 1 ? "file" : "files"
  }`;
}

function findingLocation(
  findingId: string,
  content: DestinationContent,
): string | null {
  const claimId = `${findingClaimIdPrefix}${findingId}`;
  const quote = content.quotes.find((item) => item.claimIds.includes(claimId));
  if (quote === undefined) return null;
  const basename = quote.evidence.path.split("/").pop() ?? quote.evidence.path;
  const focusLine =
    quote.focusByClaimId.get(claimId)?.[0]?.startLine ??
    quote.evidence.startLine;
  return `${basename}:${focusLine}`;
}

export function ExplanationPanel({
  destination,
  content,
  focus,
  onFocus,
  selectedFile,
  onClose,
}: ExplanationPanelProps) {
  const unexplained = destination.kind === "unexplainedFiles";
  const nothingToExplain =
    content.entries.length === 0 &&
    content.findings.length === 0 &&
    !unexplained;
  const matchingOmissions =
    unexplained && selectedFile !== null
      ? content.omissions.filter((omission) =>
          omission.sampledPaths.includes(selectedFile.path),
        )
      : [];
  const unsampledOmissions =
    unexplained && selectedFile !== null && selectedFile.details.length === 0
      ? content.omissions.filter((omission) => omission.hasUnsampledFiles)
      : [];

  return (
    <div className="explanation-panel">
      <header className="inspector-header">
        <span className="eyebrow">Inspector</span>
        {onClose !== undefined ? (
          <button
            type="button"
            className="ghost-button inspector-close-button"
            aria-label="Close inspector"
            title="Close inspector (Esc)"
            onClick={onClose}
          >
            <Icon name="x" />
          </button>
        ) : null}
      </header>

      {content.findings.length === 0 ? null : (
        <section className="explanation-findings" aria-label="Findings">
          <h4 className="eyebrow tabular-nums">
            Findings ({content.findings.length})
          </h4>
          <ul className="finding-list">
            {content.findings.map((finding) => {
              const findingClaimId = `${findingClaimIdPrefix}${finding.id}`;
              const isSelected =
                focus.kind === "claim" && focus.claimId === findingClaimId;
              return (
                <FindingCard
                  key={finding.id}
                  finding={finding}
                  location={findingLocation(finding.id, content)}
                  selected={isSelected}
                  onShowEvidence={() =>
                    onFocus({
                      kind: "claim",
                      claimId: findingClaimId,
                    })
                  }
                />
              );
            })}
          </ul>
        </section>
      )}

      {unexplained ? (
        <div className="explanation-unknown">
          <p className="unknown-state">Not explained by any area</p>
          {selectedFile === null ? (
            <>
              <p className="explanation-unknown-note">
                Select a file in the review tree to see why no area explains it.
              </p>
              {content.omissions.length === 0 ? null : (
                <div className="explanation-omissions-group">
                  <h4 className="explanation-omissions-heading">
                    Omission summaries
                  </h4>
                  <ul className="explanation-omissions">
                    {content.omissions.map((omission) => (
                      <li key={omission.key}>
                        {omission.label}: {omission.reason} (
                        {describeOmissionCounts(omission)})
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </>
          ) : (
            <>
              <code className="explanation-unknown-path">
                {selectedFile.path}
              </code>
              {selectedFile.details.length > 1 ? (
                <ul className="explanation-unknown-details">
                  {selectedFile.details.map((detail) => (
                    <li key={detail}>{detail}</li>
                  ))}
                </ul>
              ) : selectedFile.details.length === 1 ? (
                <p className="explanation-unknown-note">
                  {selectedFile.details[0]}
                </p>
              ) : selectedFile.note !== null ? (
                <p className="explanation-unknown-note">{selectedFile.note}</p>
              ) : null}
              {matchingOmissions.length > 0 ? (
                <div className="explanation-omissions-group">
                  <h4 className="explanation-omissions-heading">
                    Omission summary
                  </h4>
                  <ul className="explanation-omissions">
                    {matchingOmissions.map((omission) => (
                      <li key={omission.key}>
                        {omission.label}: {omission.reason} (
                        {describeOmissionCounts(omission)})
                      </li>
                    ))}
                  </ul>
                </div>
              ) : unsampledOmissions.length > 0 ? (
                <div className="explanation-omissions-group">
                  <h4 className="explanation-omissions-heading">
                    Unsampled omissions in this run
                  </h4>
                  <ul className="explanation-omissions">
                    {unsampledOmissions.map((omission) => (
                      <li key={omission.key}>
                        {omission.label}: {omission.reason} (
                        {describeOmissionCounts(omission)})
                      </li>
                    ))}
                  </ul>
                </div>
              ) : null}
            </>
          )}
        </div>
      ) : null}

      {content.entries.length === 0 ? null : (
        <section
          className="explanation-claims-section"
          aria-label="How this area works"
        >
          <h4 className="eyebrow">How this area works</h4>
          <ol className="explanation-entries">
            {content.entries.map((entry) => (
              <ExplanationEntryItem
                key={entry.key}
                entry={entry}
                focus={focus}
                onFocus={onFocus}
              />
            ))}
          </ol>
        </section>
      )}

      {nothingToExplain ? (
        <p className="unknown-state">Nothing to explain here.</p>
      ) : null}

      {content.checkerRan === false && content.entries.length > 0 ? (
        <p className="explanation-footer-caption">
          Claims cite the code they describe; independent claim checking did not
          run.
        </p>
      ) : null}
    </div>
  );
}
