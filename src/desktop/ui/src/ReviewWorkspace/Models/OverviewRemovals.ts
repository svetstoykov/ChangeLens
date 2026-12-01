import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import type { KeyedItem } from "./KeyedItem";

export interface OverviewRemovals {
  readonly summary: string;
  readonly items: readonly KeyedItem<ValidationRemoval>[];
}
