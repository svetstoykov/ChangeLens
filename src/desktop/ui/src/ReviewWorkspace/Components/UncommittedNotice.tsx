import { Icon } from "../../Visuals/Components/Icon";
import type { KeyedItem } from "../Models/KeyedItem";

export interface UncommittedNoticeProps {
  readonly notices: readonly KeyedItem<string>[];
}

export function UncommittedNotice({ notices }: UncommittedNoticeProps) {
  if (notices.length === 0) return null;

  return (
    <section className="overview-notice" aria-label="Uncommitted work">
      <Icon name="warning" />
      <div className="overview-notice-copy">
        {notices.map((notice) => (
          <p key={notice.key}>{notice.value}</p>
        ))}
      </div>
    </section>
  );
}
