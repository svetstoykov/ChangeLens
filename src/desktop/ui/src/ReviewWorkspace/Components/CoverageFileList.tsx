import type { OverviewCoverageGroup } from "../Models/OverviewCoverageGroup";
import { describeFileStatus } from "../Services/describeFileStatus";

export interface CoverageFileListProps {
  readonly groups: readonly OverviewCoverageGroup[];
}

export function CoverageFileList({ groups }: CoverageFileListProps) {
  return (
    <div className="coverage-groups">
      {groups.map((group) => (
        <section key={group.key} className="coverage-group">
          <h4 className="tabular-nums">
            {group.label} ({group.files.length})
          </h4>
          <ul className="coverage-file-list">
            {group.files.map((file) => (
              <li key={file.key} className="coverage-file">
                <div className="coverage-file-header">
                  <code className="check-detail-path" title={file.path}>
                    {file.path}
                  </code>
                  <span className="coverage-file-status">
                    {describeFileStatus(file.status)}
                  </span>
                </div>
                {file.previousPath === null ? null : (
                  <span className="coverage-file-renamed">
                    from <code>{file.previousPath}</code>
                  </span>
                )}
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
