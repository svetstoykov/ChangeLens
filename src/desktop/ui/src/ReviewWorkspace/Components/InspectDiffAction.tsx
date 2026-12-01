import { Icon } from "../../Visuals/Components/Icon";

export interface InspectDiffActionProps {
  readonly onInspect: () => void;
}

export function InspectDiffAction({ onInspect }: InspectDiffActionProps) {
  return (
    <button
      type="button"
      className="primary-button inspect-diff-action"
      onClick={onInspect}
    >
      <Icon name="compare" />
      Inspect diff
    </button>
  );
}
