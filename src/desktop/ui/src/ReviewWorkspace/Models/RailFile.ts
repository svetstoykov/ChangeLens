/** A file listed under the selected rail destination. `note` is a short rail summary; `details` lists all matching limitation reasons for unexplained files. */
export interface RailFile {
  readonly key: string;
  readonly path: string;
  readonly changed: boolean;
  readonly note: string | null;
  readonly details: readonly string[];
}
