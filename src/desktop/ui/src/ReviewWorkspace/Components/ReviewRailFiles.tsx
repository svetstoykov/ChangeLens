import { useId } from "react";
import type { RailFile } from "../Models/RailFile";
import { ReviewRailFile } from "./ReviewRailFile";

export interface ReviewRailFilesProps {
  readonly title: string;
  readonly files: readonly RailFile[];
  readonly selectedFilePath: string | null;
  readonly onSelectFile: (file: RailFile) => void;
}

/** Lists the current destination's changed files, followed by its unchanged context files. */
export function ReviewRailFiles({
  title,
  files,
  selectedFilePath,
  onSelectFile,
}: ReviewRailFilesProps) {
  const contextHeadingId = useId();
  if (files.length === 0) return null;
  const changedFiles = files.filter((file) => file.changed);
  const contextFiles = files.filter((file) => !file.changed);
  return (
    <div className="review-rail-files-group">
      {changedFiles.length === 0 ? null : (
        <ul
          className="review-rail-files"
          aria-label={
            contextFiles.length === 0
              ? `Files in ${title}`
              : `Changed files in ${title}`
          }
        >
          {changedFiles.map((file) => (
            <ReviewRailFile
              key={file.key}
              file={file}
              isSelected={file.path === selectedFilePath}
              onSelect={onSelectFile}
            />
          ))}
        </ul>
      )}
      {contextFiles.length === 0 ? null : (
        <>
          <p className="review-rail-files-label" id={contextHeadingId}>
            Context
          </p>
          <ul className="review-rail-files" aria-labelledby={contextHeadingId}>
            {contextFiles.map((file) => (
              <ReviewRailFile
                key={file.key}
                file={file}
                isSelected={file.path === selectedFilePath}
                onSelect={onSelectFile}
              />
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
