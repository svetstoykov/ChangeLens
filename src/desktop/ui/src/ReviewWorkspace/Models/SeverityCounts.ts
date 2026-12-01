import type { ReadingFindingSeverity } from "../../Analysis/Models/ReadingFindingSeverity";

export type SeverityCounts = Readonly<Record<ReadingFindingSeverity, number>>;
