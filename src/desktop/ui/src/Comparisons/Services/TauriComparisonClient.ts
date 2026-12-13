import { invokeAction } from "../../Actions/Services/invokeAction";
import type { ComparisonClient } from "../Interfaces/ComparisonClient";
import type { ComparisonFreshness } from "../Models/ComparisonFreshness";
import type { ComparisonTargetPage } from "../Models/ComparisonTargetPage";
import type { PreparedComparison } from "../Models/PreparedComparison";
import type { RemoteBaselineState } from "../Models/RemoteBaselineState";

export class TauriComparisonClient implements ComparisonClient {
  async listTargets(request: {
    readonly path: string;
    readonly query?: string;
    readonly after?: string;
    readonly targetSetToken?: string;
  }): Promise<ComparisonTargetPage> {
    const { path, query, after, targetSetToken } = request;
    const arguments_ = {
      path,
      ...(query === undefined ? {} : { query }),
      ...(after === undefined ? {} : { after }),
      ...(targetSetToken === undefined ? {} : { targetSetToken }),
    };
    return invokeAction<ComparisonTargetPage>(
      "comparison_list_targets",
      arguments_,
    );
  }

  async prepare(request: {
    readonly path: string;
    readonly target: string;
    readonly source?: string;
  }): Promise<PreparedComparison> {
    const { path, target, source } = request;
    return invokeAction<PreparedComparison>("comparison_prepare", {
      path,
      target,
      ...(source === undefined ? {} : { source }),
    });
  }

  async checkFreshness(request: {
    readonly path: string;
    readonly target: string;
    readonly source?: string;
    readonly freshnessToken: string;
  }): Promise<ComparisonFreshness> {
    const { path, target, source, freshnessToken } = request;
    return invokeAction<ComparisonFreshness>("comparison_check_freshness", {
      path,
      target,
      ...(source === undefined ? {} : { source }),
      freshnessToken,
    });
  }

  async checkRemoteBaseline(request: {
    readonly path: string;
    readonly target: string;
  }): Promise<RemoteBaselineState> {
    return invokeAction<RemoteBaselineState>(
      "comparison_check_remote_baseline",
      request,
    );
  }

  async refreshRemoteBaseline(request: {
    readonly path: string;
    readonly target: string;
  }): Promise<{ readonly remoteRevision: string }> {
    return invokeAction<{ readonly remoteRevision: string }>(
      "comparison_refresh_remote_baseline",
      request,
    );
  }
}
