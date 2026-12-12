import type { ReadingLimitation } from "../../Analysis/Models/ReadingLimitation";
import type { ReadingLimitationKind } from "../../Analysis/Models/ReadingLimitationKind";
import type { KeyedItem } from "../Models/KeyedItem";
import { describeLimitationReason } from "../Services/describeLimitationReason";

export interface LimitationListProps {
  readonly limitations: readonly KeyedItem<ReadingLimitation>[];
}

export function LimitationList({ limitations }: LimitationListProps) {
  return (
    <ul className="check-detail-list">
      {limitations.map(({ key, value }) => (
        <li key={key} className="check-detail">
          <span className="check-detail-kind">
            {describeLimitationKind(value.kind)}
          </span>
          {value.path === null ? null : (
            <code className="check-detail-path">{value.path}</code>
          )}
          <p className="check-detail-text">
            {describeLimitationReason(value.detail)}
          </p>
        </li>
      ))}
    </ul>
  );
}

function describeLimitationKind(kind: ReadingLimitationKind): string {
  switch (kind) {
    case "fileNotRead":
      return "File not read";
    case "fileNotQuoted":
      return "File not quoted";
    case "uncommittedWorkExcluded":
      return "Uncommitted work excluded";
  }
}
