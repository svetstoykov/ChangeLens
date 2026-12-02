import type { RailFile } from "../Models/RailFile";

export interface ReviewRailFileProps {
  readonly file: RailFile;
  readonly isSelected: boolean;
  readonly onSelect: (file: RailFile) => void;
}

/** One file row: basename, optional directory, and an optional note explaining its context. */
export function ReviewRailFile({
  file,
  isSelected,
  onSelect,
}: ReviewRailFileProps) {
  const separatorIndex = file.path.lastIndexOf("/");
  const name = file.path.slice(separatorIndex + 1);
  const directory =
    separatorIndex === -1 ? null : file.path.slice(0, separatorIndex);
  return (
    <li>
      <button
        type="button"
        className="review-rail-file"
        title={file.path}
        aria-current={isSelected ? "true" : undefined}
        onClick={() => onSelect(file)}
      >
        <code className="review-rail-file-name">{name}</code>
        {directory === null ? null : (
          <span className="review-rail-file-dir">{directory}</span>
        )}
        {file.note === null ? null : (
          <span className="review-rail-file-note">{file.note}</span>
        )}
      </button>
    </li>
  );
}
