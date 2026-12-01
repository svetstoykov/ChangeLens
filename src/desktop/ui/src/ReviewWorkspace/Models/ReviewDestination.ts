/** Where the review workspace's content column points: the overview, one area, or the findings that belong to no area. */
export type ReviewDestination =
  | { readonly kind: "overview" }
  | { readonly kind: "area"; readonly areaId: string }
  | { readonly kind: "acrossTheChange" };
