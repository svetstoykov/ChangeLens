const parenthesizedNodeIdList =
  /\s*\(\s*n\d{2,}(?:\s*(?:,|–|-|to)\s*n\d{2,})*\s*\)/gi;

/** Removes raw internal evidence node-ID parentheticals such as `(n015, n018)` from published reading prose. */
export function sanitizeReadingProse(text: string): string {
  if (!text.includes("(")) {
    return text;
  }
  return text
    .replace(parenthesizedNodeIdList, "")
    .replace(/\s+([.,;:!?])/g, "$1")
    .replace(/[ \t]{2,}/g, " ")
    .trim();
}
