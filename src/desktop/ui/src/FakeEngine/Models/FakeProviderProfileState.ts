import type { ProviderProfileSummary } from "../../ProviderSettings/Models/ProviderProfileSummary";

/** The provider settings state the fake engine keeps across page reloads. */
export interface FakeProviderProfileState {
  readonly scenarioName: string;
  readonly profile: ProviderProfileSummary | null;
  readonly unreadableRevision: string | null;
  readonly storageFailure: boolean;
  readonly lostSaveReplyUsed: boolean;
  readonly lostRemoveReplyUsed: boolean;
  readonly staleStartPending: boolean;
  readonly calls: readonly string[];
}
