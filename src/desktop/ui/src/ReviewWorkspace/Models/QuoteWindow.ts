export interface QuoteWindow {
  readonly text: string;
  readonly startLine: number;
  readonly endLine: number;
  readonly totalLines: number;
  readonly isWindowed: boolean;
}
