import type { EvidenceFocus } from "../Models/EvidenceFocus";

/** Names what the Evidence tab currently shows, for the tab caption. */
export function describeEvidenceFocus(focus: EvidenceFocus): string {
  switch (focus.kind) {
    case "all":
      return "All evidence in this view";
    case "file":
      return `Evidence in ${focus.path}`;
    case "claim":
      return focus.nodeId === undefined
        ? "Evidence for the selected claim"
        : "Evidence for the selected citation";
    case "nodes":
      return `Evidence for ${focus.label}`;
  }
}
