import { invokeAction } from "../../Actions/Services/invokeAction";
import type { AnalysisClient } from "../Interfaces/AnalysisClient";
import type { AnalysisDeleteRunResult } from "../Models/AnalysisDeleteRunResult";
import type { AnalysisFileContent } from "../Models/AnalysisFileContent";
import type { ReadingSide } from "../Models/ReadingSide";
import type { AnalysisGetActiveResult } from "../Models/AnalysisGetActiveResult";
import type { AnalysisGetLastResult } from "../Models/AnalysisGetLastResult";
import type { AnalysisListChangedFilesResult } from "../Models/AnalysisListChangedFilesResult";
import type { AnalysisListRunsResult } from "../Models/AnalysisListRunsResult";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisStartResult } from "../Models/AnalysisStartResult";

export class TauriAnalysisClient implements AnalysisClient {
  start(
    path: string,
    target: string,
    source: string | undefined,
    freshnessToken: string,
    changeContext: string | null,
    providerRevision: string,
  ): Promise<AnalysisStartResult> {
    return invokeAction<AnalysisStartResult>("analysis_start", {
      path,
      target,
      ...(source === undefined ? {} : { source }),
      freshnessToken,
      changeContext,
      providerRevision,
    });
  }

  getActive(path: string): Promise<AnalysisGetActiveResult> {
    return invokeAction<AnalysisGetActiveResult>("analysis_get_active", {
      path,
    });
  }

  getLast(path: string): Promise<AnalysisGetLastResult> {
    return invokeAction<AnalysisGetLastResult>("analysis_get_last", { path });
  }

  listRuns(path: string): Promise<AnalysisListRunsResult> {
    return invokeAction<AnalysisListRunsResult>("analysis_list_runs", { path });
  }

  deleteRun(runId: string): Promise<AnalysisDeleteRunResult> {
    return invokeAction<AnalysisDeleteRunResult>("analysis_delete_run", {
      runId,
    });
  }

  pollRun(runId: string): Promise<AnalysisRunSummary> {
    return invokeAction<AnalysisRunSummary>("analysis_poll_run", { runId });
  }

  cancel(runId: string): Promise<void> {
    return invokeAction<void>("analysis_cancel", { runId });
  }

  listChangedFiles(runId: string): Promise<AnalysisListChangedFilesResult> {
    return invokeAction<AnalysisListChangedFilesResult>(
      "analysis_list_changed_files",
      { runId },
    );
  }

  getFileContent(
    runId: string,
    path: string,
    side: ReadingSide,
  ): Promise<AnalysisFileContent> {
    return invokeAction<AnalysisFileContent>("analysis_get_file_content", {
      runId,
      path,
      side,
    });
  }
}
