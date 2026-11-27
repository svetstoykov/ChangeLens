import type { ActionErrorEntry } from "./ActionErrorEntry";

export interface ActionErrorPresentation {
  readonly title: string;
  readonly entries: readonly ActionErrorEntry[];
  readonly requestId?: string;
}
