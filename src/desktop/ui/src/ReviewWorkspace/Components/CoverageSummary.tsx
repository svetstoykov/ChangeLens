import type { ActionError } from "../../Actions/Models/ActionError";
import { Icon } from "../../Visuals/Components/Icon";
import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import type { OverviewCoverage } from "../Models/OverviewCoverage";
import type { OverviewStructural } from "../Models/OverviewStructural";
import {
  describeTruncatedTests,
  describeUnsupportedLanguages,
} from "../Services/projectStructuralSummary";
import { ChangedFilesCoverageList } from "./ChangedFilesCoverageList";
import { CoverageFileList } from "./CoverageFileList";

export interface CoverageSummaryProps {
  readonly coverage: OverviewCoverage;
  readonly structural: OverviewStructural;
  readonly loadError: ActionError | null;
  readonly onOpenChangedFile?: (file: OverviewChangedFile) => void;
}

function describeStaticTestsValue(structural: OverviewStructural): {
  readonly label: string;
  readonly tone: "verified" | "unknown" | "neutral";
} {
  if (structural.status === "notAnalyzed") {
    return { label: "Not analyzed", tone: "unknown" };
  }
  if (structural.status === "noSupportedLanguages") {
    return { label: "Unsupported", tone: "unknown" };
  }
  if (structural.relatedTestCaseCount > 0) {
    return {
      label: `${structural.relatedTestCaseCount} linked`,
      tone: "verified",
    };
  }
  if (structural.relatedTestFileCount > 0) {
    return {
      label: `${structural.relatedTestFileCount} ${structural.relatedTestFileCount === 1 ? "file" : "files"}`,
      tone: "verified",
    };
  }
  return { label: "None linked", tone: "neutral" };
}

export function CoverageSummary({
  coverage,
  structural,
  loadError,
  onOpenChangedFile,
}: CoverageSummaryProps) {
  const { explained, changed, unexplained, files } = coverage;
  const unexplainedCount =
    unexplained?.reduce((total, group) => total + group.files.length, 0) ?? 0;
  const explainedLabel =
    changed === null ? `${explained}` : `${explained} / ${changed}`;
  const testsStat = describeStaticTestsValue(structural);
  const unsupportedNote = describeUnsupportedLanguages(structural);
  const truncatedNote = describeTruncatedTests(structural);

  return (
    <section
      className="overview-rail-card overview-coverage"
      aria-labelledby="overview-coverage-heading"
    >
      <header className="rail-card-header">
        <h3 id="overview-coverage-heading" className="eyebrow">
          Coverage &amp; tests
        </h3>
      </header>

      <dl className="rail-stat-list tabular-nums">
        <div className="rail-stat-row">
          <dt>Explained files</dt>
          <dd>{explainedLabel}</dd>
        </div>
        <div className="rail-stat-row">
          <dt>Static related tests</dt>
          <dd data-tone={testsStat.tone}>{testsStat.label}</dd>
        </div>
        {unexplained !== null ? (
          <div className="rail-stat-row">
            <dt>Unexplained files</dt>
            <dd data-tone={unexplainedCount > 0 ? "warning" : "neutral"}>
              {unexplainedCount}
            </dd>
          </div>
        ) : null}
      </dl>

      {unsupportedNote !== null ? (
        <p className="rail-card-note">{unsupportedNote}</p>
      ) : null}
      {truncatedNote !== null ? (
        <p className="rail-card-note">{truncatedNote}</p>
      ) : null}
      {loadError !== null ? (
        <p className="rail-card-note">
          The list of changed files could not be loaded.
        </p>
      ) : null}

      {files !== null && files.length > 0 && onOpenChangedFile !== undefined ? (
        <details className="rail-disclosure">
          <summary>
            <span className="tabular-nums">Changed files ({files.length})</span>
            <Icon name="chevronDown" />
          </summary>
          <ChangedFilesCoverageList
            files={files}
            onOpenChangedFile={onOpenChangedFile}
          />
        </details>
      ) : null}

      {unexplained !== null && unexplained.length > 0 ? (
        <details className="rail-disclosure">
          <summary>
            <span className="tabular-nums">
              Unexplained files ({unexplainedCount})
            </span>
            <Icon name="chevronDown" />
          </summary>
          <CoverageFileList groups={unexplained} />
        </details>
      ) : null}
    </section>
  );
}
