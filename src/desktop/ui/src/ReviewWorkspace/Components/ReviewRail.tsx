import { useEffect, useRef } from "react";
import { Icon } from "../../Visuals/Components/Icon";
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
  readonly mobileOpen?: boolean;
  readonly onCloseMobile?: () => void;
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
  mobileOpen = false,
  onCloseMobile,
  onSelectFile,
  onNavigate,
}: ReviewRailProps) {
  const railRef = useRef<HTMLElement>(null);

  useEffect(() => {
    if (railRef.current !== null) keepCurrentRailItemVisible(railRef.current);
  }, [destination]);

  const showUnexplainedFiles =
    unexplainedFileCount !== null && unexplainedFileCount > 0;

  function navigateAndClose(next: ReviewDestination): void {
    onNavigate(next);
    onCloseMobile?.();
  }

  function selectFileAndClose(file: RailFile): void {
    onSelectFile(file);
    onCloseMobile?.();
  }

  return (
    <>
      {mobileOpen && onCloseMobile !== undefined ? (
        <div
          className="review-rail-backdrop"
          aria-hidden="true"
          onClick={onCloseMobile}
        />
      ) : null}
      <nav
        ref={railRef}
        className="review-rail"
        data-mobile-open={mobileOpen ? "true" : undefined}
        aria-label="Review sections"
      >
        <div className="review-rail-mobile-header">
          <span className="eyebrow">Review tree</span>
          {onCloseMobile !== undefined ? (
            <button
              type="button"
              className="ghost-button review-rail-close"
              aria-label="Close review sections"
              onClick={onCloseMobile}
            >
              <Icon name="x" />
            </button>
          ) : null}
        </div>

        <ul className="review-rail-list">
          <li>
            <button
              type="button"
              className="review-rail-item"
              aria-current={
                destination.kind === "overview" ? "true" : undefined
              }
              onClick={() => navigateAndClose({ kind: "overview" })}
            >
              <span className="review-rail-title">Overview</span>
            </button>
          </li>
        </ul>

        {areaCards.length === 0 ? null : (
          <div className="review-rail-section">
            <p
              className="review-rail-label tabular-nums"
              id="review-rail-areas"
            >
              Areas ({areaCards.length})
            </p>
            <ol
              className="review-rail-list"
              aria-labelledby="review-rail-areas"
            >
              {areaCards.map((card) => {
                const isCurrent =
                  destination.kind === "area" && destination.areaId === card.id;
                return (
                  <li key={card.id}>
                    <button
                      type="button"
                      className="review-rail-item"
                      title={card.title}
                      aria-current={isCurrent ? "true" : undefined}
                      aria-label={describeRailItem(
                        `${card.number}. ${card.title}`,
                        card.findingCounts,
                      )}
                      onClick={() =>
                        navigateAndClose({ kind: "area", areaId: card.id })
                      }
                    >
                      <span
                        className="review-rail-number tabular-nums"
                        aria-hidden="true"
                      >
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
                        onSelectFile={selectFileAndClose}
                      />
                    ) : null}
                  </li>
                );
              })}
            </ol>
          </div>
        )}

        {acrossTheChangeCounts !== null || showUnexplainedFiles ? (
          <div className="review-rail-section">
            <ul className="review-rail-list">
              {acrossTheChangeCounts === null ? null : (
                <li>
                  <button
                    type="button"
                    className="review-rail-item"
                    aria-current={
                      destination.kind === "acrossTheChange"
                        ? "true"
                        : undefined
                    }
                    aria-label={describeRailItem(
                      "Across the change",
                      acrossTheChangeCounts,
                    )}
                    onClick={() =>
                      navigateAndClose({ kind: "acrossTheChange" })
                    }
                  >
                    <span className="review-rail-title">Across the change</span>
                    <ReviewRailCounts counts={acrossTheChangeCounts} />
                  </button>
                  {destination.kind === "acrossTheChange" ? (
                    <ReviewRailFiles
                      title="Across the change"
                      files={files}
                      selectedFilePath={selectedFilePath}
                      onSelectFile={selectFileAndClose}
                    />
                  ) : null}
                </li>
              )}
              {showUnexplainedFiles ? (
                <li>
                  <button
                    type="button"
                    className="review-rail-item"
                    aria-current={
                      destination.kind === "unexplainedFiles"
                        ? "true"
                        : undefined
                    }
                    aria-label={`Unexplained files, ${unexplainedFileCount} ${
                      unexplainedFileCount === 1 ? "file" : "files"
                    }`}
                    onClick={() =>
                      navigateAndClose({ kind: "unexplainedFiles" })
                    }
                  >
                    <span className="review-rail-title">Unexplained files</span>
                    <span
                      className="review-rail-muted tabular-nums"
                      aria-hidden="true"
                    >
                      {unexplainedFileCount}
                    </span>
                  </button>
                  {destination.kind === "unexplainedFiles" ? (
                    <ReviewRailFiles
                      title="Unexplained files"
                      files={files}
                      selectedFilePath={selectedFilePath}
                      onSelectFile={selectFileAndClose}
                    />
                  ) : null}
                </li>
              ) : null}
            </ul>
          </div>
        ) : null}
      </nav>
    </>
  );
}

function describeRailItem(
  title: string,
  counts: SeverityCounts | null,
): string {
  const summary = counts === null ? "" : describeSeveritySummary(counts);
  return summary === "" ? title : `${title}, ${summary}`;
}
