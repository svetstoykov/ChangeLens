import type { ProviderModelOption } from "./ProviderModelOption";

export interface ProviderModelsResult {
  readonly models: readonly ProviderModelOption[];
  readonly manualEntryAllowed: boolean;
}
