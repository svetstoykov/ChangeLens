import type { ProviderId } from "../Models/ProviderId";
import type { ProviderModelsResult } from "../Models/ProviderModelsResult";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import type { ProviderSettingsGetResult } from "../Models/ProviderSettingsGetResult";
import type { ProviderSettingsTestAndSaveRequest } from "../Models/ProviderSettingsTestAndSaveRequest";

export interface ProviderSettingsClient {
  getProviderSettings(): Promise<ProviderSettingsGetResult>;
  listProviderModels(provider: ProviderId): Promise<ProviderModelsResult>;
  testAndSaveProvider(
    request: ProviderSettingsTestAndSaveRequest,
  ): Promise<ProviderProfileSummary>;
  removeProvider(expectedRevision: string): Promise<void>;
}
