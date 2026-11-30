import type { KeyedItem } from "../Models/KeyedItem";
import type { OverviewOmission } from "../Models/OverviewOmission";

export interface OmissionListProps {
  readonly omissions: readonly KeyedItem<OverviewOmission>[];
}

export function OmissionList({ omissions }: OmissionListProps) {
  return (
    <ul className="check-detail-list">
      {omissions.map(({ key, value }) => (
        <li key={key} className="check-detail">
          <dl className="omission-counts">
            <div>
              <dt>Total</dt>
              <dd>{value.summary.totalCount}</dd>
            </div>
            <div>
              <dt>Sampled</dt>
              <dd>{value.summary.sampleCount}</dd>
            </div>
            <div>
              <dt>Resolved</dt>
              <dd>{value.summary.resolvedSampleCount}</dd>
            </div>
          </dl>
          <p className="check-detail-text">{value.summary.reason}</p>
          {value.paths.length > 0 ? (
            <ul className="omission-paths">
              {value.paths.map((path) => (
                <li key={path}>
                  <code>{path}</code>
                </li>
              ))}
            </ul>
          ) : null}
        </li>
      ))}
    </ul>
  );
}
