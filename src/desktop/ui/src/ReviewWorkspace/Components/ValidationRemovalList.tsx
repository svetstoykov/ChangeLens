import type { ValidationRemoval } from "../../Analysis/Models/ValidationRemoval";
import type { KeyedItem } from "../Models/KeyedItem";
import { describeValidationRemovalScope } from "../Services/describeValidationRemovalScope";

export interface ValidationRemovalListProps {
  readonly removals: readonly KeyedItem<ValidationRemoval>[];
}

export function ValidationRemovalList({
  removals,
}: ValidationRemovalListProps) {
  return (
    <ul className="validation-removal-list">
      {removals.map(({ key, value }) => (
        <li key={key}>
          <span className="validation-removal-scope">
            {describeValidationRemovalScope(value.scope)}
          </span>
          <code className="validation-removal-id">{value.id}</code>
          <p className="validation-removal-reason">{value.reason}</p>
        </li>
      ))}
    </ul>
  );
}
