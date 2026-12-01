import type { OverviewCoverageGroup } from "../Models/OverviewCoverageGroup";

export interface CoverageFileListProps {
  readonly groups: readonly OverviewCoverageGroup[];
}

export function CoverageFileList({ groups }: CoverageFileListProps) {
  return (
    <div className="coverage-groups">
      {groups.map((group) => (
        <section key={group.key} className="coverage-group">
          <h4>
            {group.label} ({group.files.length})
          </h4>
          <ul className="coverage-file-list">
            {group.files.map((file) => (
              <li key={file.key} className="coverage-file">
                <code className="check-detail-path">{file.path}</code>
                <span className="coverage-file-status">
                  {file.status}
                  {file.previousPath === null
                    ? ""
                    : ` from ${file.previousPath}`}
                </span>
                {file.detail === null ? null : (
                  <p className="check-detail-text">{file.detail}</p>
                )}
              </li>
            ))}
          </ul>
        </section>
      ))}
    </div>
  );
}
