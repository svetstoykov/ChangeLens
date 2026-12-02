/** What the Evidence tab shows: every quote of the destination, one file's quotes, one claim's quotes, or the quotes of named evidence nodes. */
export type EvidenceFocus =
  | { readonly kind: "all" }
  | { readonly kind: "file"; readonly path: string }
  | { readonly kind: "claim"; readonly claimId: string }
  | {
      readonly kind: "nodes";
      readonly label: string;
      readonly nodeIds: readonly string[];
    };
