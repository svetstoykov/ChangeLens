import type { ProviderConnection } from "./ProviderConnection";
import type { ProviderId } from "./ProviderId";

export interface ProviderProfileSummary {
  readonly revision: string;
  readonly provider: ProviderId;
  readonly connection: ProviderConnection;
  readonly model: string;
  readonly contextWindowTokens: number;
  readonly maxOutputTokens: number;
  readonly inputLimitTokens?: number;
  readonly port?: number;
  readonly keySaved: boolean;
  readonly destination: string;
}
