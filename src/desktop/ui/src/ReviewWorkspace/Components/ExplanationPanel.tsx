import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceFocus } from "../Models/EvidenceFocus";
import type { RailFile } from "../Models/RailFile";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import { ExplanationEntryItem } from "./ExplanationEntryItem";
import { FindingCard } from "./FindingCard";

export interface ExplanationPanelProps {
  readonly destination: WorkspaceDestination;
  readonly content: DestinationContent;
  readonly focus: EvidenceFocus;
  readonly onFocus: (focus: EvidenceFocus) => void;
  readonly selectedFile: RailFile | null;
}

export function ExplanationPanel({
  destination,
  content,
  focus,
  onFocus,
  selectedFile,
}: ExplanationPanelProps) {
  const unexplained = destination.kind === "unexplainedFiles";
  const nothingToExplain =
    content.entries.length === 0 &&
    content.findings.length === 0 &&
    !unexplained;

  return (
    <div className="explanation-panel">
      {content.checkerRan === false && content.entries.length > 0 ? (
        <p className="explanation-notice">
          Claims cite the code they describe but weren&apos;t independently
          checked.
        </p>
      ) : null}
      {unexplained ? (
        <div className="explanation-unknown">
          <p className="unknown-state">Not explained by any area</p>
          {selectedFile === null ? (
            <p className="explanation-unknown-note">
              Select a file in the rail to see why no area explains it.
            </p>
          ) : (
            <>
              <code className="explanation-unknown-path">
                {selectedFile.path}
              </code>
              {selectedFile.note === null ? null : (
                <p className="explanation-unknown-note">{selectedFile.note}</p>
              )}
            </>
          )}
        </div>
      ) : null}
      {content.entries.length === 0 ? null : (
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
      )}
      {content.findings.length === 0 ? null : (
        <section className="explanation-findings" aria-label="Findings">
          <h4>Findings ({content.findings.length})</h4>
          <ul className="finding-list">
            {content.findings.map((finding) => (
              <FindingCard
                key={finding.id}
                finding={finding}
                onShowEvidence={() =>
                  onFocus({
                    kind: "claim",
                    claimId: `${findingClaimIdPrefix}${finding.id}`,
                  })
                }
              />
            ))}
          </ul>
        </section>
      )}
      {nothingToExplain ? (
        <p className="unknown-state">Nothing to explain here.</p>
      ) : null}
    </div>
  );
}
