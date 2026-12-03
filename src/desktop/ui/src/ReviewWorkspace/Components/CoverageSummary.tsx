import type { ActionError } from "../../Actions/Models/ActionError";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { OverviewCoverage } from "../Models/OverviewCoverage";
import { pluralize } from "../Services/pluralize";
import { ChangedFilesCoverageList } from "./ChangedFilesCoverageList";
import { CoverageFileList } from "./CoverageFileList";

export interface CoverageSummaryProps {
  readonly coverage: OverviewCoverage;
  readonly loadError: ActionError | null;
  readonly onOpenChangedFile?: (file: OverviewChangedFile) => void;
}

export function CoverageSummary({
  coverage,
  loadError,
  onOpenChangedFile,
}: CoverageSummaryProps) {
  const { explained, changed, unexplained, files } = coverage;
  const unexplainedCount =
    unexplained?.reduce((total, group) => total + group.files.length, 0) ?? 0;
  const heading =
    changed === null
      ? `${explained} changed ${pluralize(explained, "file", "files")} explained by an area`
      : `${explained} of ${changed} changed ${pluralize(changed, "file", "files")} explained by an area`;

  return (
    <div className="overview-coverage">
      {unexplained !== null && unexplained.length > 0 ? (
        <details className="check-disclosure">
          <summary>
            {heading} · {unexplainedCount} not explained
          </summary>
          <CoverageFileList groups={unexplained} />
        </details>
      ) : (
        <p>{heading}</p>
      )}
      {files !== null && files.length > 0 && onOpenChangedFile !== undefined ? (
        <details className="check-disclosure">
          <summary>Changed files ({files.length})</summary>
          <ChangedFilesCoverageList
            files={files}
            onOpenChangedFile={onOpenChangedFile}
          />
        </details>
      ) : null}
      {loadError === null ? null : (
        <p className="check-note">
          The list of changed files could not be loaded.
        </p>
      )}
    </div>
  );
}
