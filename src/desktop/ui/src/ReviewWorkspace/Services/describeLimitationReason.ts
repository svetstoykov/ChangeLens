import { limitationReasonSeparator } from "../Constants/readingLimitationConstants";

const tokenMap: Readonly<Record<string, string>> = {
  noDisclosedNodeForChangedFile:
    "No evidence snippet was disclosed for this changed file",
  policyInvariantViolated: "Excluded by context policy",
  matchedValueWithheldByPolicy: "Matched value withheld by context policy",
  excluded: "Excluded by context policy",
  quotedFromUnchangedFile: "Quoted from an unchanged file",
  exceededCharacterCap: "Exceeded context character cap",
  "larger than the configured blob bound":
    "Skipped because the file exceeds the analysis size limit",
  "exceeds the analysis size limit":
    "Skipped because the file exceeds the analysis size limit",
  "binary content": "Binary file — skipped",
  "unreadable content": "Unreadable file — skipped",
};

/** Converts known raw engine limitation/omission reason tokens into plain English, leaving already human-readable descriptions intact. */
export function describeLimitationReason(raw: string): string {
  const parts = raw.split(limitationReasonSeparator).map((part) => part.trim());
  const mapped: string[] = [];
  const seen = new Set<string>();
  for (const part of parts) {
    const translated = tokenMap[part] ?? part;
    if (!seen.has(translated)) {
      seen.add(translated);
      mapped.push(translated);
    }
  }
  return mapped.join(limitationReasonSeparator);
}
