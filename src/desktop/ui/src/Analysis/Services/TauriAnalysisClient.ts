import { invokeAction } from "../../Actions/Services/invokeAction";
import type { AnalysisClient } from "../Interfaces/AnalysisClient";
import type { AnalysisGetActiveResult } from "../Models/AnalysisGetActiveResult";
import type { AnalysisRunSummary } from "../Models/AnalysisRunSummary";
import type { AnalysisStartResult } from "../Models/AnalysisStartResult";

export class TauriAnalysisClient implements AnalysisClient {
  start(
    path: string,
    target: string,
    freshnessToken: string,
    changeContext: string | null,
  ): Promise<AnalysisStartResult> {
    return invokeAction<AnalysisStartResult>("analysis_start", {
      path,
      target,
      freshnessToken,
      changeContext,
    });
  }

  getActive(path: string): Promise<AnalysisGetActiveResult> {
    return invokeAction<AnalysisGetActiveResult>("analysis_get_active", {
      path,
    });
  }

  pollRun(runId: string): Promise<AnalysisRunSummary> {
    return invokeAction<AnalysisRunSummary>("analysis_poll_run", { runId });
  }

  cancel(runId: string): Promise<void> {
    return invokeAction<void>("analysis_cancel", { runId });
  }
}
