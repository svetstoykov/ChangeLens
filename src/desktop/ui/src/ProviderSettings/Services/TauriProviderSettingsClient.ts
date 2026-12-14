import { invokeAction } from "../../Actions/Services/invokeAction";
import type { ProviderSettingsClient } from "../Interfaces/ProviderSettingsClient";
import type { ProviderId } from "../Models/ProviderId";
import type { ProviderModelsResult } from "../Models/ProviderModelsResult";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import type { ProviderSettingsGetResult } from "../Models/ProviderSettingsGetResult";
import type { ProviderSettingsTestAndSaveRequest } from "../Models/ProviderSettingsTestAndSaveRequest";

interface ProviderSettingsSavedResult {
  readonly state: "saved";
  readonly profile: ProviderProfileSummary;
}

export class TauriProviderSettingsClient implements ProviderSettingsClient {
  getProviderSettings(): Promise<ProviderSettingsGetResult> {
    return invokeAction<ProviderSettingsGetResult>("get_provider_settings");
  }

  listProviderModels(provider: ProviderId): Promise<ProviderModelsResult> {
    return invokeAction<ProviderModelsResult>("list_provider_models", {
      provider,
    });
  }

  async testAndSaveProvider(
    request: ProviderSettingsTestAndSaveRequest,
  ): Promise<ProviderProfileSummary> {
    const result = await invokeAction<ProviderSettingsSavedResult>(
      "test_and_save_provider",
      { request },
    );
    return result.profile;
  }

  async removeProvider(expectedRevision: string): Promise<void> {
    await invokeAction<{ readonly state: "removed" }>("remove_provider", {
      expectedRevision,
    });
  }
}
