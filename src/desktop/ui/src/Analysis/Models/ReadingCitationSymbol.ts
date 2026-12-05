import type { ReadingSymbolKind } from "./ReadingSymbolKind";

export interface ReadingCitationSymbol {
  readonly claimId: string;
  readonly nodeId: string;
  readonly name: string;
  readonly containerName: string | null;
  readonly kind: ReadingSymbolKind;
  readonly startLine: number;
  readonly endLine: number;
}
