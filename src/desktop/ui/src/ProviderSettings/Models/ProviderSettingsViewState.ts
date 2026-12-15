import type { ProviderProfileSummary } from "./ProviderProfileSummary";

export type ProviderSettingsViewState =
  | { readonly status: "loading" }
  | { readonly status: "absent" }
  | { readonly status: "configured"; readonly profile: ProviderProfileSummary }
  | { readonly status: "unreadable"; readonly recoveryRevision: string }
  | { readonly status: "storageFailed" };
