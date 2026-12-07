import type { CitationSymbolSummary } from "./CitationSymbolSummary";

/** Citation symbols indexed by citation key, claim, and evidence node for label and jump lookups. */
export interface CitationSymbolIndex {
  readonly byCitation: ReadonlyMap<string, CitationSymbolSummary>;
  readonly byClaim: ReadonlyMap<string, CitationSymbolSummary>;
  readonly byNode: ReadonlyMap<string, CitationSymbolSummary>;
}
