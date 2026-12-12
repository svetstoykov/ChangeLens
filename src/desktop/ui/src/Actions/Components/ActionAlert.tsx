import { Children, type ReactNode } from "react";
import { Icon } from "../../Visuals/Components/Icon";
import type { ActionError } from "../Models/ActionError";
import { presentActionError } from "../Services/presentActionError";

interface ActionAlertProps {
  readonly error: ActionError;
  readonly titlesByCode?: Readonly<Record<string, string>>;
  readonly className?: string;
  readonly children?: ReactNode;
}

export function ActionAlert({
  error,
  titlesByCode,
  className = "action-alert",
  children,
}: ActionAlertProps) {
  const presentation = presentActionError(error, titlesByCode);
  return (
    <section className={className} role="alert">
      <Icon name="alertOctagon" />
      <div>
        <strong>{presentation.title}</strong>
        <ul>
          {presentation.entries.map((entry, index) => (
            <li key={`${entry.code}-${index}`}>{entry.message}</li>
          ))}
        </ul>
        {presentation.requestId === undefined ? null : (
          <p className="alert-request-id">
            Request ID: {presentation.requestId}
          </p>
        )}
        {Children.toArray(children).length > 0 ? (
          <div className="alert-actions">{children}</div>
        ) : null}
      </div>
    </section>
  );
}
