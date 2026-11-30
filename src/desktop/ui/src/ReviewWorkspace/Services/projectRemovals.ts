import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import { validationRemovalScopeOrder } from "../Constants/validationRemovalScopeOrder";
import type { OverviewRemovals } from "../Models/OverviewRemovals";
import { describeValidationRemovalScope } from "./describeValidationRemovalScope";
import { keyByOccurrence } from "./keyByOccurrence";
import { pluralize } from "./pluralize";

/** Summarises removed draft items as counts per scope and keeps the items for on-demand details. */
export function projectRemovals(
  removals: readonly ValidationRemoval[] | null,
): OverviewRemovals | null {
  if (removals === null) return null;
  if (removals.length === 0) {
    return {
      summary: "No draft items were removed during validation.",
      items: [],
    };
  }
  const scopeCounts = validationRemovalScopeOrder.flatMap((scope) => {
    const count = removals.filter((removal) => removal.scope === scope).length;
    return count === 0
      ? []
      : [
          `${count} ${describeValidationRemovalScope(scope).toLowerCase()}${pluralize(count, "", "s")}`,
        ];
  });
  return {
    summary: `${removals.length} draft ${pluralize(removals.length, "item was", "items were")} removed during validation (${scopeCounts.join(", ")}).`,
    items: keyByOccurrence(
      removals,
      (removal) => `${removal.scope}:${removal.id}`,
    ),
  };
}
