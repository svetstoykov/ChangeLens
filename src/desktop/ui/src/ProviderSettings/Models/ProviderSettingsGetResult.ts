import type { ProviderProfileSummary } from "./ProviderProfileSummary";

export type ProviderSettingsGetResult =
  | { readonly state: "absent" }
  | {
      readonly state: "configured";
      readonly profile: ProviderProfileSummary;
    }
  | {
      readonly state: "unreadable";
      readonly recoveryRevision: string;
    };
