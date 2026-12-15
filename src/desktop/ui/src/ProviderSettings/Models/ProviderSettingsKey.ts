export type ProviderSettingsKey =
  | { readonly mode: "reuse" }
  | { readonly mode: "replace"; readonly apiKey: string };
