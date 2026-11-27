import { Icon } from "./Visuals/Components/Icon";

export type StartupStage =
  "checkingEngine" | "loadingLocalState" | "restoringRepository";

const headingsByStage: Readonly<Record<StartupStage, string>> = {
  checkingEngine: "Connecting to the local engine",
  loadingLocalState: "Loading local state",
  restoringRepository: "Restoring your repository",
};

interface StartupProgressProps {
  readonly stage: StartupStage;
}

export function StartupProgress({ stage }: StartupProgressProps) {
  return (
    <section className="application-state" role="status">
      <span className="state-illustration state-illustration-loading">
        <Icon name="refresh" />
      </span>
      <p className="eyebrow">Starting ChangeLens</p>
      <h2>{headingsByStage[stage]}</h2>
      <p>Preparing durable local workspace metadata and repository facts.</p>
    </section>
  );
}
