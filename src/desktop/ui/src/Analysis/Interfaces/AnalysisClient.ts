import type { AnalysisDeleteRunResult } from "../Models/AnalysisDeleteRunResult";
import type { AnalysisFileContent } from "../Models/AnalysisFileContent";
import type { ReadingSide } from "../Models/ReadingSide";
import type { AnalysisGetActiveResult } from "../Models/AnalysisGetActiveResult";
import type { AnalysisGetLastResult } from "../Models/AnalysisGetLastResult";
import type { AnalysisListChangedFilesResult } from "../Models/AnalysisListChangedFilesResult";
import type { AnalysisListRunsResult } from "../Models/AnalysisListRunsResult";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisStartResult } from "../Models/AnalysisStartResult";

export interface AnalysisClient {
  start(
    path: string,
    target: string,
    source: string | undefined,
    freshnessToken: string,
    changeContext: string | null,
    providerRevision: string,
  ): Promise<AnalysisStartResult>;
  getActive(path: string): Promise<AnalysisGetActiveResult>;
  getLast(path: string): Promise<AnalysisGetLastResult>;
  listRuns(path: string): Promise<AnalysisListRunsResult>;
  deleteRun(runId: string): Promise<AnalysisDeleteRunResult>;
  pollRun(runId: string): Promise<AnalysisRunSummary>;
  cancel(runId: string): Promise<void>;
  listChangedFiles(runId: string): Promise<AnalysisListChangedFilesResult>;
  getFileContent(
    runId: string,
    path: string,
    side: ReadingSide,
  ): Promise<AnalysisFileContent>;
}
