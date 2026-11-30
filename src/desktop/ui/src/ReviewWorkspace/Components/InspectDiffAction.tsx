import { Icon } from "../../Visuals/Components/Icon";
import { jumpToAnchor } from "../Services/jumpToAnchor";

export interface InspectDiffActionProps {
  readonly anchorId: string;
}

export function InspectDiffAction({ anchorId }: InspectDiffActionProps) {
  return (
    <button
      type="button"
      className="primary-button inspect-diff-action"
      onClick={() => jumpToAnchor(anchorId)}
    >
      <Icon name="compare" />
      Inspect diff
    </button>
  );
}
