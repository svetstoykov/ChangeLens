import type { RefObject } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { ActionAlert } from "../../Actions/Components/ActionAlert";
import { repositoryErrorTitles } from "../Constants/repositoryErrorTitles";
import { Icon } from "../../Visuals/Components/Icon";
import type { RecentRepository } from "../Models/RecentRepository";

interface RepositoriesDestinationProps {
  readonly repositories: readonly RecentRepository[];
  readonly headingRef: RefObject<HTMLHeadingElement | null>;
  readonly currentRepositoryId: string | null;
  readonly error: ActionError | null;
  readonly busyRepositoryId: string | null;
  readonly onOpen: (repository: RecentRepository) => void;
  readonly onRemove: (repository: RecentRepository) => void;
  readonly onChooseAnother: () => void;
}

export function RepositoriesDestination({
  repositories,
  headingRef,
  currentRepositoryId,
  error,
  busyRepositoryId,
  onOpen,
  onRemove,
  onChooseAnother,
}: RepositoriesDestinationProps) {
  const isBusy = busyRepositoryId !== null;

  return (
    <section
      className="repositories-destination"
      aria-labelledby="repositories-heading"
    >
      <header className="repositories-page-header">
        <div className="repositories-page-heading">
          <p className="eyebrow">Local repository history</p>
          <h2 id="repositories-heading" ref={headingRef} tabIndex={-1}>
            Repositories
          </h2>
          <p className="repositories-page-subtitle">
            Reopen recent worktrees or remove ChangeLens metadata. Repository
            files are never modified.
          </p>
        </div>
        <button
          className="primary-button repositories-choose-button"
          type="button"
          disabled={isBusy}
          onClick={onChooseAnother}
        >
          <Icon name="folder" />
          Choose repository
        </button>
      </header>
      {error !== null ? (
        <ActionAlert error={error} titlesByCode={repositoryErrorTitles} />
      ) : null}
      {repositories.length === 0 ? (
        <section className="repositories-empty-state">
          <Icon name="folder" />
          <h3>No recent repositories</h3>
          <p>Choose a local Git worktree to add it to ChangeLens history.</p>
        </section>
      ) : (
        <ul className="repository-history-list">
          {repositories.map((repository) => {
            const isCurrent = repository.repositoryId === currentRepositoryId;
            return (
              <li
                key={repository.repositoryId}
                data-current={isCurrent ? "true" : undefined}
              >
                <div className="repository-history-info">
                  <div className="repository-history-title-row">
                    <strong>{repository.name}</strong>
                    {isCurrent ? (
                      <span className="verified-badge">Current</span>
                    ) : null}
                  </div>
                  <code title={repository.canonicalPath}>
                    {repository.canonicalPath}
                  </code>
                  <div className="repository-history-meta">
                    <span>
                      Opened{" "}
                      {new Date(
                        repository.lastOpenedAtUnixMilliseconds,
                      ).toLocaleString()}
                    </span>
                    {repository.preferredTarget ? (
                      <span>
                        · Baseline <code>{repository.preferredTarget}</code>
                      </span>
                    ) : null}
                  </div>
                </div>
                <div className="repository-history-actions">
                  <button
                    className="secondary-button"
                    type="button"
                    aria-label={`Open ${repository.name}`}
                    disabled={isBusy}
                    onClick={() => onOpen(repository)}
                  >
                    Open
                  </button>
                  <button
                    className="ghost-button repository-remove-button"
                    type="button"
                    aria-label={`Remove ${repository.name} from history`}
                    disabled={isBusy}
                    onClick={() => onRemove(repository)}
                  >
                    Remove
                  </button>
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}
