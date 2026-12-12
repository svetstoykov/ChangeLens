import type { AnalysisFileContent } from "../Models/AnalysisFileContent";
import type { ReadingSide } from "../Models/ReadingSide";
import type { AnalysisGetActiveResult } from "../Models/AnalysisGetActiveResult";
import type { AnalysisGetLastResult } from "../Models/AnalysisGetLastResult";
import type { AnalysisListChangedFilesResult } from "../Models/AnalysisListChangedFilesResult";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisStartResult } from "../Models/AnalysisStartResult";

export interface AnalysisClient {
  start(
    path: string,
    target: string,
    source: string | undefined,
    freshnessToken: string,
    changeContext: string | null,
  ): Promise<AnalysisStartResult>;
  getActive(path: string): Promise<AnalysisGetActiveResult>;
  getLast(path: string): Promise<AnalysisGetLastResult>;
  pollRun(runId: string): Promise<AnalysisRunSummary>;
  cancel(runId: string): Promise<void>;
  listChangedFiles(runId: string): Promise<AnalysisListChangedFilesResult>;
  getFileContent(
    runId: string,
    path: string,
    side: ReadingSide,
  ): Promise<AnalysisFileContent>;
}
