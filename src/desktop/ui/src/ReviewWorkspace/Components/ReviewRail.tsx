import { useEffect, useRef } from "react";
import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import type { RailFile } from "../Models/RailFile";
import type { ReviewDestination } from "../Models/ReviewDestination";
import type { SeverityCounts } from "../Models/SeverityCounts";
import { describeSeveritySummary } from "../Services/describeSeveritySummary";
import { keepCurrentRailItemVisible } from "../Services/keepCurrentRailItemVisible";
import { ReviewRailCounts } from "./ReviewRailCounts";
import { ReviewRailFiles } from "./ReviewRailFiles";

export interface ReviewRailProps {
  readonly areaCards: readonly OverviewAreaCard[];
  readonly acrossTheChangeCounts: SeverityCounts | null;
  readonly destination: ReviewDestination;
  readonly unexplainedFileCount: number | null;
  readonly files: readonly RailFile[];
  readonly selectedFilePath: string | null;
  readonly onSelectFile: (file: RailFile) => void;
  readonly onNavigate: (destination: ReviewDestination) => void;
}

export function ReviewRail({
  areaCards,
  acrossTheChangeCounts,
  destination,
  unexplainedFileCount,
  files,
  selectedFilePath,
  onSelectFile,
  onNavigate,
}: ReviewRailProps) {
  const railRef = useRef<HTMLElement>(null);

  useEffect(() => {
    if (railRef.current !== null) keepCurrentRailItemVisible(railRef.current);
  }, [destination]);

  const showUnexplainedFiles =
    unexplainedFileCount !== null && unexplainedFileCount > 0;

  return (
    <nav ref={railRef} className="review-rail" aria-label="Review sections">
      <ul className="review-rail-list">
        <li>
          <button
            type="button"
            className="review-rail-item"
            aria-current={destination.kind === "overview" ? "true" : undefined}
            onClick={() => onNavigate({ kind: "overview" })}
          >
            <span className="review-rail-title">Overview</span>
          </button>
        </li>
      </ul>
      {areaCards.length === 0 ? null : (
        <>
          <p className="review-rail-label" id="review-rail-areas">
            Areas
          </p>
          <ol className="review-rail-list" aria-labelledby="review-rail-areas">
            {areaCards.map((card) => {
              const isCurrent =
                destination.kind === "area" && destination.areaId === card.id;
              return (
                <li key={card.id}>
                  <button
                    type="button"
                    className="review-rail-item"
                    aria-current={isCurrent ? "true" : undefined}
                    aria-label={describeRailItem(
                      `${card.number}. ${card.title}`,
                      card.findingCounts,
                    )}
                    onClick={() =>
                      onNavigate({ kind: "area", areaId: card.id })
                    }
                  >
                    <span className="review-rail-number" aria-hidden="true">
                      {card.number}
                    </span>
                    <span className="review-rail-title">{card.title}</span>
                    <ReviewRailCounts counts={card.findingCounts} />
                  </button>
                  {isCurrent ? (
                    <ReviewRailFiles
                      title={card.title}
                      files={files}
                      selectedFilePath={selectedFilePath}
                      onSelectFile={onSelectFile}
                    />
                  ) : null}
                </li>
              );
            })}
          </ol>
        </>
      )}
      {acrossTheChangeCounts === null ? null : (
        <ul className="review-rail-list">
          <li>
            <button
              type="button"
              className="review-rail-item"
              aria-current={
                destination.kind === "acrossTheChange" ? "true" : undefined
              }
              aria-label={describeRailItem(
                "Across the change",
                acrossTheChangeCounts,
              )}
              onClick={() => onNavigate({ kind: "acrossTheChange" })}
            >
              <span className="review-rail-title">Across the change</span>
              <ReviewRailCounts counts={acrossTheChangeCounts} />
            </button>
            {destination.kind === "acrossTheChange" ? (
              <ReviewRailFiles
                title="Across the change"
                files={files}
                selectedFilePath={selectedFilePath}
                onSelectFile={onSelectFile}
              />
            ) : null}
          </li>
        </ul>
      )}
      {showUnexplainedFiles ? (
        <ul className="review-rail-list">
          <li>
            <button
              type="button"
              className="review-rail-item"
              aria-current={
                destination.kind === "unexplainedFiles" ? "true" : undefined
              }
              aria-label={`Unexplained files, ${unexplainedFileCount} ${
                unexplainedFileCount === 1 ? "file" : "files"
              }`}
              onClick={() => onNavigate({ kind: "unexplainedFiles" })}
            >
              <span className="review-rail-title">Unexplained files</span>
              <span className="review-rail-muted" aria-hidden="true">
                ({unexplainedFileCount})
              </span>
            </button>
            {destination.kind === "unexplainedFiles" ? (
              <ReviewRailFiles
                title="Unexplained files"
                files={files}
                selectedFilePath={selectedFilePath}
                onSelectFile={onSelectFile}
              />
            ) : null}
          </li>
        </ul>
      ) : null}
    </nav>
  );
}

function describeRailItem(
  title: string,
  counts: SeverityCounts | null,
): string {
  const summary = counts === null ? "" : describeSeveritySummary(counts);
  return summary === "" ? title : `${title}, ${summary}`;
}
