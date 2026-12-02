import type { EvidenceFocus } from "../Models/EvidenceFocus";

/** Names what the Evidence tab currently shows, for the tab caption. */
export function describeEvidenceFocus(focus: EvidenceFocus): string {
  switch (focus.kind) {
    case "all":
      return "All evidence in this view";
    case "file":
      return `Evidence in ${focus.path}`;
    case "claim":
      return "Evidence for the selected claim";
    case "nodes":
      return `Evidence for ${focus.label}`;
  }
}
