/** Where the review workspace's content column points: the overview, one area, the findings that belong to no area, or the changed files no area explains. */
export type ReviewDestination =
  | { readonly kind: "overview" }
  | { readonly kind: "area"; readonly areaId: string }
  | { readonly kind: "acrossTheChange" }
  | { readonly kind: "unexplainedFiles" };
