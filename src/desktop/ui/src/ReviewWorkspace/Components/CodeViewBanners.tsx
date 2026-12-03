import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";

export interface CodeViewBannersProps {
  readonly before: AnalysisFileContent | null;
  readonly after: AnalysisFileContent | null;
  readonly isChangedFile: boolean;
  readonly isUnexplained: boolean;
  readonly totalRedacted: number;
}

function describeRedactedLines(totalRedacted: number): string {
  return totalRedacted === 1
    ? "1 secret-matching line redacted in this view."
    : `${totalRedacted} secret-matching lines redacted in this view.`;
}

export function CodeViewBanners({
  before,
  after,
  isChangedFile,
  isUnexplained,
  totalRedacted,
}: CodeViewBannersProps) {
  const exceededAnalysisLimit =
    before?.exceededAnalysisBlobLimit === true ||
    after?.exceededAnalysisBlobLimit === true;

  const banners: string[] = [];
  if (exceededAnalysisLimit) {
    banners.push(
      "Skipped by analysis (exceeds the analysis file-size limit). Showing the frozen diff with no AI explanation or findings.",
    );
  } else if (isUnexplained && isChangedFile) {
    banners.push(
      "Not explained by any area. Showing the frozen diff without annotations.",
    );
  }
  if (totalRedacted > 0) {
    banners.push(describeRedactedLines(totalRedacted));
  }

  if (banners.length === 0) {
    return null;
  }

  return (
    <div className="code-view-banners">
      {banners.map((banner) => (
        <p className="code-view-banner" key={banner}>
          {banner}
        </p>
      ))}
    </div>
  );
}
