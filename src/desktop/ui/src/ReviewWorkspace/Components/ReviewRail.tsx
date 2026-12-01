import { useEffect, useRef } from "react";
import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import type { ReviewDestination } from "../Models/ReviewDestination";
import type { SeverityCounts } from "../Models/SeverityCounts";
import { describeSeveritySummary } from "../Services/describeSeveritySummary";
import { keepCurrentRailItemVisible } from "../Services/keepCurrentRailItemVisible";
import { ReviewRailCounts } from "./ReviewRailCounts";

export interface ReviewRailProps {
  readonly areaCards: readonly OverviewAreaCard[];
  readonly acrossTheChangeCounts: SeverityCounts | null;
  readonly destination: ReviewDestination;
  readonly onNavigate: (destination: ReviewDestination) => void;
}

export function ReviewRail({
  areaCards,
  acrossTheChangeCounts,
  destination,
  onNavigate,
}: ReviewRailProps) {
  const railRef = useRef<HTMLElement>(null);

  useEffect(() => {
    if (railRef.current !== null) keepCurrentRailItemVisible(railRef.current);
  }, [destination]);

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
            {areaCards.map((card) => (
              <li key={card.id}>
                <button
                  type="button"
                  className="review-rail-item"
                  aria-current={
                    destination.kind === "area" &&
                    destination.areaId === card.id
                      ? "true"
                      : undefined
                  }
                  aria-label={describeRailItem(
                    `${card.number}. ${card.title}`,
                    card.findingCounts,
                  )}
                  onClick={() => onNavigate({ kind: "area", areaId: card.id })}
                >
                  <span className="review-rail-number" aria-hidden="true">
                    {card.number}
                  </span>
                  <span className="review-rail-title">{card.title}</span>
                  <ReviewRailCounts counts={card.findingCounts} />
                </button>
              </li>
            ))}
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
          </li>
        </ul>
      )}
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
