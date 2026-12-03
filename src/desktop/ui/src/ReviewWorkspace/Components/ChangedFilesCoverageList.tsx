import type { OverviewChangedFile } from "../Models/OverviewChangedFile";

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
      {files.map((file) => (
        <li key={file.key} className="coverage-file">
          <div className="coverage-file-header">
            <button
              type="button"
              className="coverage-file-open"
              onClick={() => onOpenChangedFile(file)}
            >
              {file.path}
            </button>
            <span className="coverage-file-status">
              {file.status}
              {file.previousPath === null ? "" : ` from ${file.previousPath}`}
            </span>
          </div>
          {file.explainingAreas.length === 0 ? (
            <>
              <span className="coverage-file-label" data-unexplained="true">
                {file.withheld ? "Withheld" : "Not explained"}
              </span>
              {file.detail === null ? null : (
                <p className="check-detail-text">{file.detail}</p>
              )}
            </>
          ) : (
            <span className="coverage-file-label">
              {file.explainingAreas
                .map((area) => `Area ${area.number}: ${area.title}`)
                .join(" · ")}
            </span>
          )}
        </li>
      ))}
    </ul>
  );
}
