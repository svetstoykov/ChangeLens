import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

/** The clean enclosing symbol of one citation, with the citation it belongs to. */
export interface CitationSymbolSummary {
  readonly claimId: string;
  readonly nodeId: string;
  readonly label: string;
  readonly path: string;
  readonly side: ReadingSide;
  readonly startLine: number;
  readonly endLine: number;
}
