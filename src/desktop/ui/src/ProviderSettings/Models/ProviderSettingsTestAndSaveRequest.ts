import type { ProviderConnection } from "./ProviderConnection";
import type { ProviderId } from "./ProviderId";
import type { ProviderSettingsKey } from "./ProviderSettingsKey";

export interface ProviderSettingsTestAndSaveRequest {
  readonly expectedRevision: string | null;
  readonly proposedRevision: string;
  readonly provider: ProviderId;
  readonly connection: ProviderConnection;
  readonly model: string;
  readonly contextWindowTokens: number;
  readonly maxOutputTokens: number;
  readonly inputLimitTokens?: number;
  readonly port?: number;
  readonly key?: ProviderSettingsKey;
}
