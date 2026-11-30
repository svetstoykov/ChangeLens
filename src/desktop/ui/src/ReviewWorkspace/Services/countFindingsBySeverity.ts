import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { SeverityCounts } from "../Models/SeverityCounts";

export function countFindingsBySeverity(
  findings: readonly ReadingFinding[],
): SeverityCounts {
  let critical = 0;
  let warning = 0;
  let info = 0;
  for (const finding of findings) {
    if (finding.severity === "critical") critical += 1;
    else if (finding.severity === "warning") warning += 1;
    else info += 1;
  }
  return { critical, warning, info };
}
