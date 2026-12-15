export interface ProviderModelOption {
  readonly id: string;
  readonly displayName: string;
  readonly contextWindowTokens: number;
  readonly maxOutputTokens: number;
  readonly inputLimitTokens?: number;
}
