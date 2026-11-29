import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import type { ComparisonTarget } from "../Models/ComparisonTarget";

/**
 * Pages through the targets matching `query` until one has exactly `fullName`.
 * Stops early, returning `undefined`, as soon as `isCurrent` reports the search was superseded,
 * so callers re-check `isCurrent` before using the result.
 */
export async function findExactTarget(
  comparisonClient: ComparisonClient,
  path: string,
  query: string,
  fullName: string,
  isCurrent: () => boolean,
): Promise<ComparisonTarget | undefined> {
  let after: string | undefined;
  let targetSetToken: string | undefined;
  do {
    const page = await comparisonClient.listTargets({
      path,
      query,
      ...(after === undefined ? {} : { after }),
      ...(targetSetToken === undefined ? {} : { targetSetToken }),
    });
    if (!isCurrent()) return undefined;
    const exactTarget = page.targets.find(
      (target) => target.fullName === fullName,
    );
    if (exactTarget !== undefined) return exactTarget;
    after = page.nextCursor ?? undefined;
    targetSetToken = page.targetSetToken;
  } while (after !== undefined);

  return undefined;
}
