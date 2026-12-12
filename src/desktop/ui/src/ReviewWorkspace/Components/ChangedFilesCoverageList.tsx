import type { OverviewChangedFile } from "../Models/OverviewChangedFile";
import { describeFileStatus } from "../Services/describeFileStatus";

export interface ChangedFilesCoverageListProps {
  readonly files: readonly OverviewChangedFile[];
  readonly onOpenChangedFile: (file: OverviewChangedFile) => void;
}

export function ChangedFilesCoverageList({
  files,
  onOpenChangedFile,
}: ChangedFilesCoverageListProps) {
  return (
    <ul className="coverage-file-list">
      {files.map((file) => {
        const statusLabel = describeFileStatus(file.status);
        const areaSummary =
          file.explainingAreas.length === 0
            ? file.withheld
              ? "Withheld"
              : "Not explained"
            : file.explainingAreas
                .map((area) => `Area ${area.number}: ${area.title}`)
                .join(" · ");

        return (
          <li key={file.key} className="coverage-file-item">
            <button
              type="button"
              className="coverage-file-row-button"
              title={file.path}
              onClick={() => onOpenChangedFile(file)}
            >
              <span className="coverage-file-header">
                <code className="coverage-file-path">{file.path}</code>
                <span className="coverage-file-status">{statusLabel}</span>
              </span>
              {file.previousPath === null ? null : (
                <span className="coverage-file-renamed">
                  from <code>{file.previousPath}</code>
                </span>
              )}
              <span
                className="coverage-file-label"
                data-unexplained={
                  file.explainingAreas.length === 0 ? "true" : undefined
                }
              >
                {areaSummary}
              </span>
              {file.detail === null ? null : (
                <span className="check-detail-text">{file.detail}</span>
              )}
            </button>
          </li>
        );
      })}
    </ul>
  );
}
