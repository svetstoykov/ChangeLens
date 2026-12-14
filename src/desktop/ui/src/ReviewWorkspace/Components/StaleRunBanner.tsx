import { Icon } from "../../Visuals/Components/Icon";

interface StaleRunBannerProps {
  readonly onRunAnalysisAgain: () => void;
}

export function StaleRunBanner({ onRunAnalysisAgain }: StaleRunBannerProps) {
  return (
    <section className="review-stale-banner" aria-label="Repository changed">
      <Icon name="warning" />
      <p role="status">
        The repository has changed since this analysis. Some evidence may no
        longer match.
      </p>
      <button
        className="secondary-button"
        type="button"
        onClick={onRunAnalysisAgain}
      >
        <Icon name="refresh" />
        Run analysis again
      </button>
    </section>
  );
}
