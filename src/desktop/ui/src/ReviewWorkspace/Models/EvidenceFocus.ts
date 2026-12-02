/** What the Evidence tab shows: every quote of the destination, one file's quotes, one claim's quotes (optionally narrowed to one node), or the quotes of named evidence nodes. */
export type EvidenceFocus =
  | { readonly kind: "all" }
  | { readonly kind: "file"; readonly path: string }
  | {
      readonly kind: "claim";
      readonly claimId: string;
      readonly nodeId?: string;
    }
  | {
      readonly kind: "nodes";
      readonly key: string;
      readonly label: string;
      readonly nodeIds: readonly string[];
    };
