/** A file listed under the selected rail destination. `note` explains why an unexplained file has no area. */
export interface RailFile {
  readonly key: string;
  readonly path: string;
  readonly changed: boolean;
  readonly note: string | null;
}
