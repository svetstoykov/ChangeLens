import type { ProviderSettingsClient } from "../Interfaces/ProviderSettingsClient";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import type { ProviderSettingsViewState } from "../Models/ProviderSettingsViewState";
import { toProviderSettingsViewState } from "./toProviderSettingsViewState";

export type SaveReconciliation =
  | { readonly kind: "saved"; readonly profile: ProviderProfileSummary }
  | { readonly kind: "state"; readonly state: ProviderSettingsViewState };

export type RemoveReconciliation =
  | { readonly kind: "removed" }
  | { readonly kind: "state"; readonly state: ProviderSettingsViewState };

/**
 * Reads the stored provider settings after a reply was lost, so a save that
 * already wrote its revision is not tested again.
 */
export async function reconcileSaveReply(
  client: ProviderSettingsClient,
  proposedRevision: string,
): Promise<SaveReconciliation> {
  const state = toProviderSettingsViewState(await client.getProviderSettings());
  if (
    state.status === "configured" &&
    state.profile.revision === proposedRevision
  ) {
    return { kind: "saved", profile: state.profile };
  }
  return { kind: "state", state };
}

/**
 * Reads the stored provider settings after a remove reply was lost, so an
 * applied removal is not requested again.
 */
export async function reconcileRemoveReply(
  client: ProviderSettingsClient,
): Promise<RemoveReconciliation> {
  const state = toProviderSettingsViewState(await client.getProviderSettings());
  return state.status === "absent"
    ? { kind: "removed" }
    : { kind: "state", state };
}
