const statusLabels: Readonly<Record<string, string>> = {
  added: "Added",
  modified: "Modified",
  deleted: "Deleted",
  renamed: "Renamed",
  copied: "Copied",
  typeChanged: "Type changed",
  unchanged: "Unchanged",
};

/** Converts a raw Git/analysis file-status token into plain user-facing copy. */
export function describeFileStatus(status: string): string {
  const known = statusLabels[status];
  if (known !== undefined) {
    return known;
  }
  return status
    .replace(/([a-z0-9])([A-Z])/g, "$1 $2")
    .replace(/^./, (character) => character.toUpperCase());
}
