/** Which linked tests the Tests tab lists for the open destination. */
export type TestsScope =
  | { readonly kind: "area"; readonly areaId: string }
  | { readonly kind: "unexplained" }
  | { readonly kind: "all" };
