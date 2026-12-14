import type { ProviderProfileSummary } from "../../ProviderSettings/Models/ProviderProfileSummary";
import type { ProviderId } from "../../ProviderSettings/Models/ProviderId";

/**
 * The initial provider state and command behavior a `fakeProvider` scenario
 * exposes. Settings changes during a session persist in the fake snapshot.
 */
export interface FakeProviderScenario {
  readonly name: string;
  readonly initial: "absent" | "configured" | "unreadable" | "storageFailed";
  readonly profile?: ProviderProfileSummary;
  readonly recoveryRevision?: string;
  readonly busy?: boolean;
  readonly testFailureCode?: string;
  readonly lostSaveReply?: boolean;
  readonly lostRemoveReply?: boolean;
  readonly staleRevisionOnStart?: boolean;
  readonly delayedProvider?: ProviderId;
  readonly delayedModelsMs?: number;
}
