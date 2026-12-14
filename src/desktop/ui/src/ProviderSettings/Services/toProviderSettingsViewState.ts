import type { ProviderSettingsGetResult } from "../Models/ProviderSettingsGetResult";
import type { ProviderSettingsViewState } from "../Models/ProviderSettingsViewState";

export function toProviderSettingsViewState(
  result: ProviderSettingsGetResult,
): ProviderSettingsViewState {
  switch (result.state) {
    case "absent":
      return { status: "absent" };
    case "configured":
      return { status: "configured", profile: result.profile };
    case "unreadable":
      return {
        status: "unreadable",
        recoveryRevision: result.recoveryRevision,
      };
  }
}
