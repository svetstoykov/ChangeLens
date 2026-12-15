import type { InvokeArgs } from "@tauri-apps/api/core";
import { analysisErrorCodes } from "../../Analysis/Constants/analysisErrorCodes";
import type { AnalysisFact } from "../../Analysis/Models/AnalysisFact";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";
import type { AnalysisFindingCounts } from "../../Analysis/Models/AnalysisFindingCounts";
import type { AnalysisGetActiveResult } from "../../Analysis/Models/AnalysisGetActiveResult";
import type { AnalysisGetLastResult } from "../../Analysis/Models/AnalysisGetLastResult";
import type { AnalysisDeleteRunResult } from "../../Analysis/Models/AnalysisDeleteRunResult";
import type { AnalysisListRunsResult } from "../../Analysis/Models/AnalysisListRunsResult";
import type { AnalysisRunFreshness } from "../../Analysis/Models/AnalysisRunFreshness";
import type { AnalysisRunHistoryEntry } from "../../Analysis/Models/AnalysisRunHistoryEntry";
import {
  ANALYSIS_ACTIVE_STAGE_ORDER,
  type AnalysisActiveStage,
  type AnalysisRunState,
  type AnalysisTerminalRunState,
} from "../../Analysis/Models/AnalysisRunState";
import type { AnalysisListChangedFilesResult } from "../../Analysis/Models/AnalysisListChangedFilesResult";
import type { AnalysisRunSummary } from "../../Analysis/Models/AnalysisRunSummary";
import type { AnalysisStartResult } from "../../Analysis/Models/AnalysisStartResult";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";
import type { ComparisonTarget } from "../../Comparisons/Models/ComparisonTarget";
import type { ComparisonTargetPage } from "../../Comparisons/Models/ComparisonTargetPage";
import type { RemoteBaselineState } from "../../Comparisons/Models/RemoteBaselineState";
import type { RepositoryDescriptor } from "../../Repositories/Models/RepositoryDescriptor";
import type { OpenedRepository } from "../../Repositories/Models/OpenedRepository";
import type { RepositoryHistory } from "../../Repositories/Models/RepositoryHistory";
import type { RepositoryRestoreResult } from "../../Repositories/Models/RepositoryRestoreResult";
import {
  providerDefinition,
  providerDestination,
} from "../../ProviderSettings/Constants/providerCatalog";
import { providerSettingsErrorCodes } from "../../ProviderSettings/Constants/providerSettingsErrorCodes";
import type { ProviderId } from "../../ProviderSettings/Models/ProviderId";
import { providerIds } from "../../ProviderSettings/Models/ProviderId";
import type { ProviderModelsResult } from "../../ProviderSettings/Models/ProviderModelsResult";
import type { ProviderProfileSummary } from "../../ProviderSettings/Models/ProviderProfileSummary";
import type { ProviderSettingsGetResult } from "../../ProviderSettings/Models/ProviderSettingsGetResult";
import type { ProviderSettingsTestAndSaveRequest } from "../../ProviderSettings/Models/ProviderSettingsTestAndSaveRequest";
import type { ColorTheme } from "../../Visuals/Models/ColorTheme";
import { openInVsCodeCommand } from "../../ReviewWorkspace/Constants/editorLinkConstants";
import type { FakeEditorLinkCall } from "../Models/FakeEditorLinkCall";
import type { FakeEngineSnapshot } from "../Models/FakeEngineSnapshot";
import type { FakeFile } from "../Models/FakeFile";
import type { FakeProviderProfileState } from "../Models/FakeProviderProfileState";
import type { FakeProviderScenario } from "../Models/FakeProviderScenario";
import type { FakeRun } from "../Models/FakeRun";
import type { FakeScenario } from "../Models/FakeScenario";
import { classifyFakeChangedFileKind } from "./classifyFakeChangedFileKind";
import { fakeFiles } from "./fakeFileData";
import {
  defaultFakeProviderProfile,
  fakeProviderCatalog,
} from "./fakeProviderData";
import {
  fakeFreshnessToken,
  fakeReadingModel,
  fakeRepository,
  fakeRepositoryId,
  fakeSecondRepository,
  fakeSecondRepositoryId,
  fakeTargets,
  prepareFakeComparison,
} from "./fakeSampleData";
import { defaultFakeProviderScenario } from "./providerScenarios";
import { composeScenarioFileContent } from "./scenarioFileContent";

const stageDurationMs = 1500;
const outcomeDurationMs = 400;
const snapshotStorageKey = "changelens.fakeEngine";

export type FakeRunOutcome = "failed" | "interrupted" | "cancelled";

/**
 * Stand-in for the Tauri commands the UI invokes, used when the UI runs in a
 * plain browser. Its state survives page reloads through `sessionStorage`, so
 * it lasts as long as the browser tab. Every command named in
 * `failingCommands` rejects with an operation error shaped like the one the
 * Rust shell sends. When `scenario` is set, every completed run takes its
 * reading model, changed files, and facts from it. When `reviewFailureReason`
 * is set, every completed run reports a failed review with that reason.
 * Optional `fakeStage` pins active runs at a single stage, and `fakeRunOutcome`
 * terminates started runs rapidly in that state.
 */
export class FakeEngine {
  private readonly failingCommands: ReadonlySet<string>;
  private readonly reviewFailureReason: ReadingReviewFailureReason | null;
  private readonly scenario: FakeScenario | null;
  private readonly fakeStage: AnalysisActiveStage | null;
  private readonly fakeRunOutcome: FakeRunOutcome | null;
  private readonly startupError: string | null;
  private readonly providerScenario: FakeProviderScenario;
  private readonly runs = new Map<string, FakeRun>();
  private editorLinkCalls: FakeEditorLinkCall[] = [];
  private colorTheme: ColorTheme | null = null;
  private isInHistory = false;
  private lastOpenedAt = 0;
  private nextRunNumber = 1;
  private providerProfile: ProviderProfileSummary | null = null;
  private providerUnreadableRevision: string | null = null;
  private providerStorageFailure = false;
  private providerLostSaveReplyUsed = false;
  private providerLostRemoveReplyUsed = false;
  private providerStaleStartPending = false;
  private providerCalls: string[] = [];
  private providerStateLoaded = false;

  constructor(
    failingCommands: ReadonlySet<string>,
    reviewFailureReason: ReadingReviewFailureReason | null,
    scenario: FakeScenario | null,
    fakeStage: AnalysisActiveStage | null = null,
    fakeRunOutcome: FakeRunOutcome | null = null,
    startupError: string | null = null,
    providerScenario: FakeProviderScenario = defaultFakeProviderScenario,
  ) {
    this.failingCommands = failingCommands;
    this.reviewFailureReason = reviewFailureReason;
    this.scenario = scenario;
    this.fakeStage = fakeStage;
    this.fakeRunOutcome = fakeRunOutcome;
    this.startupError = startupError;
    this.providerScenario = providerScenario;
    this.load();
    this.seedProviderState();
    this.seedHistoryRuns();
    this.seedBusyProviderRun();
  }

  handle(command: string, args: InvokeArgs | undefined): unknown {
    try {
      return this.dispatch(command, args);
    } finally {
      this.save();
    }
  }

  recordCopyPathLine(text: string): void {
    this.editorLinkCalls.push({ kind: "copyPathLine", text });
    this.save();
  }

  getEditorLinkCalls(): readonly FakeEditorLinkCall[] {
    return [...this.editorLinkCalls];
  }

  clearEditorLinkCalls(): void {
    this.editorLinkCalls = [];
    this.save();
  }

  private load(): void {
    const saved = window.sessionStorage.getItem(snapshotStorageKey);
    if (saved === null) return;
    const snapshot = JSON.parse(saved) as FakeEngineSnapshot;
    this.colorTheme = snapshot.colorTheme;
    this.isInHistory = snapshot.isInHistory;
    this.lastOpenedAt = snapshot.lastOpenedAt;
    this.nextRunNumber = snapshot.nextRunNumber;
    this.editorLinkCalls = [...(snapshot.editorLinkCalls ?? [])];
    for (const run of snapshot.runs) this.runs.set(run.runId, run);
    const provider = snapshot.provider;
    if (
      provider !== undefined &&
      provider.scenarioName === this.providerScenario.name
    ) {
      this.providerProfile = provider.profile;
      this.providerUnreadableRevision = provider.unreadableRevision;
      this.providerStorageFailure = provider.storageFailure;
      this.providerLostSaveReplyUsed = provider.lostSaveReplyUsed;
      this.providerLostRemoveReplyUsed = provider.lostRemoveReplyUsed;
      this.providerStaleStartPending = provider.staleStartPending;
      this.providerCalls = [...provider.calls];
      this.providerStateLoaded = true;
    }
  }

  private save(): void {
    const provider: FakeProviderProfileState = {
      scenarioName: this.providerScenario.name,
      profile: this.providerProfile,
      unreadableRevision: this.providerUnreadableRevision,
      storageFailure: this.providerStorageFailure,
      lostSaveReplyUsed: this.providerLostSaveReplyUsed,
      lostRemoveReplyUsed: this.providerLostRemoveReplyUsed,
      staleStartPending: this.providerStaleStartPending,
      calls: this.providerCalls,
    };
    const snapshot: FakeEngineSnapshot = {
      colorTheme: this.colorTheme,
      isInHistory: this.isInHistory,
      lastOpenedAt: this.lastOpenedAt,
      nextRunNumber: this.nextRunNumber,
      runs: [...this.runs.values()],
      editorLinkCalls: this.editorLinkCalls,
      provider,
    };
    window.sessionStorage.setItem(snapshotStorageKey, JSON.stringify(snapshot));
  }

  private seedProviderState(): void {
    if (this.providerStateLoaded) return;
    this.providerProfile =
      this.providerScenario.initial === "configured"
        ? (this.providerScenario.profile ?? defaultFakeProviderProfile)
        : null;
    this.providerUnreadableRevision =
      this.providerScenario.initial === "unreadable"
        ? (this.providerScenario.recoveryRevision ?? "rev-fake-recovery-01")
        : null;
    this.providerStorageFailure =
      this.providerScenario.initial === "storageFailed";
    this.providerStaleStartPending =
      this.providerScenario.staleRevisionOnStart === true;
    this.providerStateLoaded = true;
  }

  getProviderCalls(): readonly string[] {
    return [...this.providerCalls];
  }

  clearProviderCalls(): void {
    this.providerCalls = [];
    this.save();
  }

  private dispatch(command: string, args: InvokeArgs | undefined): unknown {
    if (this.startupError !== null && command === "engine_check_status") {
      throw {
        kind: "operation",
        requestId: "fake-request-invalid-params",
        errors: [
          {
            type: "Validation",
            code: "fake.invalidParameter",
            message: this.startupError,
          },
        ],
      };
    }
    if (this.failingCommands.has(command)) {
      throw {
        kind: "operation",
        requestId: `fake-request-${command}`,
        errors: [
          {
            type: "ExternalDependencyFailure",
            code: "fake.injectedFailure",
            message: `The fake engine failed ${command} on request.`,
          },
        ],
      };
    }

    const values = (args ?? {}) as Readonly<Record<string, unknown>>;

    switch (command) {
      case "engine_check_status":
        return null;
      case "preference_get_color_theme":
        return { colorTheme: this.colorTheme };
      case "preference_set_color_theme":
        this.colorTheme = values.colorTheme as ColorTheme;
        return null;
      case "select_repository_folder":
        return fakeRepository.canonicalPath;
      case "repository_open":
        return this.openRepository(values.path as string | undefined);
      case "repository_restore_last":
        return this.restoreLast();
      case "repository_list_recent":
        return this.listRecent();
      case "repository_remove_recent":
        this.isInHistory = false;
        return null;
      case "comparison_list_targets":
        return this.listTargets(values.query as string | undefined);
      case "comparison_prepare":
        return prepareFakeComparison(
          this.findTarget(values.target as string),
          this.resolveSource(values.source),
          this.repository(),
        );
      case "comparison_check_freshness":
        return this.checkFreshness(
          values.target as string,
          values.source as string | undefined,
          values.freshnessToken as string,
        );
      case "comparison_check_remote_baseline":
        return this.checkRemoteBaseline(values.target as string);
      case "comparison_refresh_remote_baseline":
        return {
          remoteRevision: this.findTarget(values.target as string).revision,
        };
      case "analysis_start":
        return this.startAnalysis(
          values.path as string,
          values.target as string,
          this.resolveSource(values.source),
          values.changeContext as string | null,
          values.providerRevision as string,
        );
      case "analysis_get_active":
        return this.getActive(values.path as string);
      case "analysis_get_last":
        return this.getLast(values.path as string);
      case "analysis_list_runs":
        return this.listRuns(values.path as string);
      case "analysis_delete_run":
        return this.deleteRun(values.runId as string);
      case "analysis_poll_run":
        return this.summarize(this.findRun(values.runId as string));
      case "analysis_cancel":
        this.findRun(values.runId as string).cancelledAt ??= Date.now();
        return null;
      case "analysis_list_changed_files":
        return this.listChangedFiles(values.runId as string);
      case "analysis_get_file_content":
        return this.getFileContent(
          values.runId as string,
          values.path as string,
          values.side as ReadingSide,
        );
      case openInVsCodeCommand:
        this.editorLinkCalls.push({
          kind: "openInVsCode",
          repositoryPath: values.repositoryPath as string,
          path: values.path as string,
          line: values.line as number,
        });
        return null;
      case "get_provider_settings":
        return this.getProviderSettings();
      case "list_provider_models":
        return this.listProviderModels(values.provider as string);
      case "test_and_save_provider":
        return this.testAndSaveProvider(
          values.request as ProviderSettingsTestAndSaveRequest,
        );
      case "remove_provider":
        return this.removeProvider(values.expectedRevision as string);
      default:
        throw new Error(`The fake engine does not implement ${command}.`);
    }
  }

  private repository(): RepositoryDescriptor {
    return this.scenario?.repository ?? fakeRepository;
  }

  /** Resolves the repository a command path refers to. */
  private repositoryForPath(path: string): RepositoryDescriptor {
    return this.providerScenario.busy &&
      path === fakeSecondRepository.canonicalPath
      ? fakeSecondRepository
      : this.repository();
  }

  private repositoryIdForPath(path: string): string {
    return this.repositoryForPath(path) === fakeSecondRepository
      ? fakeSecondRepositoryId
      : fakeRepositoryId;
  }

  private getProviderSettings(): ProviderSettingsGetResult {
    this.providerCalls.push("get_provider_settings");
    if (this.providerStorageFailure) {
      throw this.operationError(
        "ExternalDependencyFailure",
        providerSettingsErrorCodes.storageFailed,
      );
    }
    if (this.providerUnreadableRevision !== null) {
      return {
        state: "unreadable",
        recoveryRevision: this.providerUnreadableRevision,
      };
    }
    if (this.providerProfile === null) {
      return { state: "absent" };
    }
    return { state: "configured", profile: this.providerProfile };
  }

  private listProviderModels(
    provider: string,
  ): ProviderModelsResult | Promise<ProviderModelsResult> {
    this.providerCalls.push("list_provider_models");
    if (!(providerIds as readonly string[]).includes(provider)) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.invalidProvider,
      );
    }
    const result = fakeProviderCatalog[provider as ProviderId];
    const delay =
      this.providerScenario.delayedProvider === provider
        ? (this.providerScenario.delayedModelsMs ?? 0)
        : 0;
    if (delay <= 0) return result;
    return new Promise((resolve) => {
      window.setTimeout(() => resolve(result), delay);
    });
  }

  private testAndSaveProvider(request: ProviderSettingsTestAndSaveRequest): {
    readonly state: "saved";
    readonly profile: ProviderProfileSummary;
  } {
    this.providerCalls.push("test_and_save_provider");
    if (this.providerWritesBusy()) {
      throw this.operationError("Conflict", providerSettingsErrorCodes.busy);
    }
    if (this.providerStorageFailure) {
      throw this.operationError(
        "ExternalDependencyFailure",
        providerSettingsErrorCodes.storageFailed,
      );
    }
    if ((request.expectedRevision ?? null) !== this.currentProviderRevision()) {
      throw this.operationError(
        "Conflict",
        providerSettingsErrorCodes.staleRevision,
      );
    }
    if (!(providerIds as readonly string[]).includes(request.provider)) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.invalidProfile,
      );
    }
    const definition = providerDefinition(request.provider);
    if (request.connection !== definition.connection) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.invalidProfile,
      );
    }
    if (request.contextWindowTokens <= 0 || request.maxOutputTokens <= 0) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.invalidProfile,
      );
    }
    if (request.maxOutputTokens > request.contextWindowTokens) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.invalidProfile,
      );
    }
    if (request.connection === "local") {
      if (
        request.port === undefined ||
        request.port < 1 ||
        request.port > 65535
      ) {
        throw this.operationError(
          "Validation",
          providerSettingsErrorCodes.invalidProfile,
        );
      }
    } else {
      const key = request.key;
      if (key === undefined) {
        throw this.operationError(
          "Validation",
          providerSettingsErrorCodes.invalidProfile,
        );
      }
      if (key.mode === "reuse") {
        const canReuse =
          this.providerProfile !== null &&
          this.providerProfile.keySaved &&
          this.providerProfile.provider === request.provider &&
          this.providerProfile.connection === request.connection;
        if (!canReuse) {
          throw this.operationError(
            "Validation",
            providerSettingsErrorCodes.invalidProfile,
          );
        }
      } else if (key.apiKey.trim().length === 0) {
        throw this.operationError(
          "Validation",
          providerSettingsErrorCodes.invalidProfile,
        );
      }
    }
    if (this.providerScenario.testFailureCode !== undefined) {
      throw this.operationError(
        "ExternalDependencyFailure",
        this.providerScenario.testFailureCode,
      );
    }

    const profile: ProviderProfileSummary = {
      revision: request.proposedRevision,
      provider: request.provider,
      connection: request.connection,
      model: request.model,
      contextWindowTokens: request.contextWindowTokens,
      maxOutputTokens: request.maxOutputTokens,
      ...(request.inputLimitTokens === undefined
        ? {}
        : { inputLimitTokens: request.inputLimitTokens }),
      ...(request.port === undefined ? {} : { port: request.port }),
      keySaved: request.connection === "apiKey",
      destination: providerDestination(request.provider, request.port ?? null),
    };
    this.providerProfile = profile;
    this.providerUnreadableRevision = null;
    this.providerStorageFailure = false;

    if (
      this.providerScenario.lostSaveReply &&
      !this.providerLostSaveReplyUsed
    ) {
      this.providerLostSaveReplyUsed = true;
      throw this.transportTimeout("test_and_save_provider");
    }

    return { state: "saved", profile };
  }

  private removeProvider(expectedRevision: string): {
    readonly state: "removed";
  } {
    this.providerCalls.push("remove_provider");
    if (this.providerWritesBusy()) {
      throw this.operationError("Conflict", providerSettingsErrorCodes.busy);
    }
    if (this.providerStorageFailure) {
      throw this.operationError(
        "ExternalDependencyFailure",
        providerSettingsErrorCodes.storageFailed,
      );
    }
    if (expectedRevision !== this.currentProviderRevision()) {
      throw this.operationError(
        "Conflict",
        providerSettingsErrorCodes.staleRevision,
      );
    }
    this.profileRemoved();
    if (
      this.providerScenario.lostRemoveReply &&
      !this.providerLostRemoveReplyUsed
    ) {
      this.providerLostRemoveReplyUsed = true;
      throw this.transportTimeout("remove_provider");
    }
    return { state: "removed" };
  }

  private profileRemoved(): void {
    this.providerProfile = null;
    this.providerUnreadableRevision = null;
  }

  private currentProviderRevision(): string | null {
    return this.providerProfile?.revision ?? this.providerUnreadableRevision;
  }

  /** Mirrors the engine's global busy check: any active or pending run blocks provider writes. */
  private providerWritesBusy(): boolean {
    return (
      this.providerScenario.busy ||
      [...this.runs.values()].some((run) => !this.isTerminal(run))
    );
  }

  private assertProviderForStart(providerRevision: string): void {
    if (this.providerStorageFailure) {
      throw this.operationError(
        "ExternalDependencyFailure",
        providerSettingsErrorCodes.storageFailed,
      );
    }
    if (this.providerUnreadableRevision !== null) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.unreadable,
      );
    }
    if (this.providerProfile === null) {
      throw this.operationError(
        "Validation",
        providerSettingsErrorCodes.notConfigured,
      );
    }
    if (
      this.providerScenario.staleRevisionOnStart &&
      this.providerStaleStartPending
    ) {
      this.providerStaleStartPending = false;
      const current = this.providerProfile;
      const alternateModel = fakeProviderCatalog[current.provider].models.find(
        (model) => model.id !== current.model,
      );
      this.providerProfile = {
        ...current,
        revision: "rev-fake-external-02",
        ...(alternateModel === undefined
          ? {}
          : {
              model: alternateModel.id,
              contextWindowTokens: alternateModel.contextWindowTokens,
              maxOutputTokens: alternateModel.maxOutputTokens,
              inputLimitTokens: alternateModel.inputLimitTokens,
            }),
      };
      throw this.operationError(
        "Conflict",
        providerSettingsErrorCodes.staleRevision,
      );
    }
    if (providerRevision !== this.providerProfile.revision) {
      throw this.operationError(
        "Conflict",
        providerSettingsErrorCodes.staleRevision,
      );
    }
  }

  private transportTimeout(command: string) {
    return {
      kind: "transport",
      requestId: `fake-response-${command}`,
      errors: [
        {
          type: "Timeout",
          code: "transport.responseTimeout",
          message:
            "The fake engine did not receive a reply before the deadline.",
        },
      ],
    };
  }

  private targets(): readonly ComparisonTarget[] {
    return this.scenario?.targets ?? fakeTargets;
  }

  private openRepository(path?: string): OpenedRepository {
    this.isInHistory = true;
    this.lastOpenedAt = Date.now();
    const repository =
      path === undefined ? this.repository() : this.repositoryForPath(path);
    return {
      repositoryId:
        repository === fakeSecondRepository
          ? fakeSecondRepositoryId
          : fakeRepositoryId,
      repository,
      preferredTarget: null,
    };
  }

  private restoreLast(): RepositoryRestoreResult {
    return this.isInHistory
      ? {
          state: "restored",
          repositoryId: fakeRepositoryId,
          repository: this.repository(),
          preferredTarget: null,
        }
      : { state: "none" };
  }

  private listRecent(): RepositoryHistory {
    if (!this.isInHistory) {
      return { lastRepositoryId: null, repositories: [] };
    }
    return {
      lastRepositoryId: fakeRepositoryId,
      repositories: [
        {
          repositoryId: fakeRepositoryId,
          name: this.repository().name,
          canonicalPath: this.repository().canonicalPath,
          lastOpenedAtUnixMilliseconds: this.lastOpenedAt,
          preferredTarget: null,
        },
        ...(this.providerScenario.busy
          ? [
              {
                repositoryId: fakeSecondRepositoryId,
                name: fakeSecondRepository.name,
                canonicalPath: fakeSecondRepository.canonicalPath,
                lastOpenedAtUnixMilliseconds: this.lastOpenedAt - 1,
                preferredTarget: null,
              },
            ]
          : []),
      ],
    };
  }

  private listTargets(query: string | undefined): ComparisonTargetPage {
    const needle = query?.trim().toLowerCase() ?? "";
    const targets = this.targets();
    const main = targets[0] ?? null;
    return {
      targets: targets.filter((target) =>
        target.name.toLowerCase().includes(needle),
      ),
      suggestedTarget: needle.length === 0 ? main : null,
      nextCursor: null,
      targetSetToken: "fake-target-set",
      unsupportedTargetCount: 0,
    };
  }

  private findTarget(fullName: string) {
    const target = this.targets().find((item) => item.fullName === fullName);
    if (target === undefined) {
      throw new Error(`The fake engine has no target ${fullName}.`);
    }
    return target;
  }

  private resolveSource(value: unknown): ComparisonTarget | undefined {
    // An omitted source means the checked-out HEAD, matching the protocol.
    // A scenario's `source` describes its completed run, not the request
    // default, so it is applied when the run is summarized.
    if (typeof value === "string" && value.length > 0) {
      return this.findTarget(value);
    }
    return undefined;
  }

  private checkFreshness(
    fullName: string,
    sourceName: string | undefined,
    freshnessToken: string,
  ): { readonly state: "current" | "stale" } {
    const target = this.findTarget(fullName);
    const source =
      sourceName === undefined
        ? undefined
        : this.freshnessSource(this.findTarget(sourceName));
    const currentToken = fakeFreshnessToken(this.repository(), target, source);
    return {
      state: currentToken === freshnessToken ? "current" : "stale",
    };
  }

  private freshnessSource(source: ComparisonTarget): ComparisonTarget {
    const movedRevision = this.scenario?.movedSourceRevision;
    if (
      movedRevision === undefined ||
      this.scenario?.source?.fullName !== source.fullName
    ) {
      return source;
    }
    return { ...source, revision: movedRevision };
  }

  private checkRemoteBaseline(fullName: string): RemoteBaselineState {
    const target = this.findTarget(fullName);
    return target.kind === "remoteTracking"
      ? { state: "current", remoteRevision: target.revision }
      : { state: "noRemote" };
  }

  private startAnalysis(
    path: string,
    fullName: string,
    source: ComparisonTarget | undefined,
    changeContext: string | null,
    providerRevision: string,
  ): AnalysisStartResult {
    this.assertProviderForStart(providerRevision);

    const active = this.findActiveRun(path);
    if (active !== undefined) {
      return { state: "rejectedActive", activeRunId: active.runId };
    }

    const run: FakeRun = {
      runId: `fake-run-${this.nextRunNumber++}`,
      path,
      prepared: prepareFakeComparison(
        this.findTarget(fullName),
        source,
        this.repositoryForPath(path),
      ),
      requestedAt: Date.now(),
      changeContextProvided: (changeContext ?? "").trim().length > 0,
      cancelledAt: null,
    };
    this.runs.set(run.runId, run);
    return {
      state: "accepted",
      runId: run.runId,
      requestedAt: run.requestedAt,
    };
  }

  private getActive(path: string): AnalysisGetActiveResult {
    const active = this.findActiveRun(path);
    return active === undefined
      ? { state: "none" }
      : { state: "active", run: this.summarize(active) };
  }

  private getLast(path: string): AnalysisGetLastResult {
    const completed = [...this.runs.values()]
      .filter(
        (run) => run.path === path && this.isCompletedState(this.stateOf(run)),
      )
      .sort((left, right) => right.requestedAt - left.requestedAt)[0];
    if (completed === undefined) {
      return { state: "none" };
    }

    const summary = this.summarize(completed);
    return {
      state: "found",
      run: {
        runId: summary.runId,
        target: summary.comparison.target,
        completedAt: summary.terminal?.terminalAt ?? completed.requestedAt,
      },
    };
  }

  private listRuns(path: string): AnalysisListRunsResult {
    const runs = [...this.runs.values()]
      .filter((run) => run.path === path && this.isTerminal(run))
      .sort((left, right) => {
        if (left.requestedAt !== right.requestedAt) {
          return right.requestedAt - left.requestedAt;
        }
        return right.runId.localeCompare(left.runId);
      });
    return { runs: runs.map((run) => this.historyEntry(run)) };
  }

  private deleteRun(runId: string): AnalysisDeleteRunResult {
    const run = this.runs.get(runId);
    if (run === undefined) {
      throw this.operationError("NotFound", analysisErrorCodes.unknownRun);
    }
    if (!this.isTerminal(run)) {
      throw this.operationError("Conflict", analysisErrorCodes.runNotFinished);
    }
    this.runs.delete(runId);
    return { state: "deleted" };
  }

  private historyEntry(run: FakeRun): AnalysisRunHistoryEntry {
    const state = this.stateOf(run) as AnalysisTerminalRunState;
    const summary = this.summarize(run);
    const findingCounts =
      run.findingCounts ?? this.publishedFindingCounts(state);
    return {
      runId: run.runId,
      requestedAt: run.requestedAt,
      terminalAt:
        run.cancelledAt ??
        run.terminalAt ??
        summary.terminal?.terminalAt ??
        run.requestedAt,
      state,
      target: run.prepared.target.fullName,
      ...(run.prepared.source === undefined
        ? {}
        : { source: run.prepared.source.fullName }),
      ...(state === "failed"
        ? {
            failureCode:
              summary.terminal?.kind === "failed"
                ? summary.terminal.failureCode
                : (run.failureCode ?? "analysis.providerUnavailable"),
          }
        : {}),
      ...(findingCounts === undefined ? {} : { findingCounts }),
      excludedUncommittedTotal: run.prepared.uncommittedFileTotal,
      freshness: this.listedFreshness(run),
    };
  }

  /** Mirrors the engine's reading-model reader: counts findings published by a completed run. */
  private publishedFindingCounts(
    state: AnalysisTerminalRunState,
  ): AnalysisFindingCounts | undefined {
    if (!this.isCompletedState(state)) return undefined;
    let critical = 0;
    let warning = 0;
    let question = 0;
    for (const finding of this.readingModel().findings) {
      if (finding.severity === "critical") {
        critical += 1;
      } else if (finding.severity === "warning") {
        warning += 1;
      } else if (finding.severity === "info") {
        question += 1;
      }
    }
    return { critical, warning, question };
  }

  private listedFreshness(run: FakeRun): AnalysisRunFreshness {
    if (run.listedFreshness !== undefined) return run.listedFreshness;
    const source =
      run.prepared.source === undefined
        ? undefined
        : this.freshnessSource(run.prepared.source);
    const currentToken = fakeFreshnessToken(
      this.repository(),
      run.prepared.target,
      source,
    );
    return currentToken === run.prepared.freshnessToken ? "current" : "stale";
  }

  private seedHistoryRuns(): void {
    const scenario = this.scenario;
    if (scenario?.historyRuns === undefined) return;
    const repository = this.repository();
    for (const spec of scenario.historyRuns) {
      if (this.runs.has(spec.runId)) continue;
      const prepared = prepareFakeComparison(
        spec.target,
        spec.source,
        repository,
      );
      this.runs.set(spec.runId, {
        runId: spec.runId,
        path: repository.canonicalPath,
        prepared: {
          ...prepared,
          uncommittedFileTotal:
            spec.excludedUncommittedTotal ?? prepared.uncommittedFileTotal,
        },
        requestedAt: spec.requestedAt,
        changeContextProvided: false,
        cancelledAt: spec.state === "cancelled" ? spec.terminalAt : null,
        terminalState: spec.state,
        terminalAt: spec.terminalAt,
        ...(spec.failureCode === undefined
          ? {}
          : { failureCode: spec.failureCode }),
        ...(spec.findingCounts === undefined
          ? {}
          : { findingCounts: spec.findingCounts }),
        listedFreshness: spec.freshness,
      });
    }
  }

  /**
   * The busy scenario keeps an analysis run active on a second repository so
   * Setup on the first repository can be inspected in its read-only busy state.
   */
  private seedBusyProviderRun(): void {
    const runId = "fake-run-busy-elsewhere-01";
    if (!this.providerScenario.busy) {
      this.runs.delete(runId);
      return;
    }
    this.isInHistory = true;
    const existing = this.runs.get(runId);
    if (existing !== undefined && !this.isTerminal(existing)) return;
    const target = (this.scenario?.targets ?? fakeTargets)[0];
    if (target === undefined) return;
    this.runs.set(runId, {
      runId,
      path: fakeSecondRepository.canonicalPath,
      prepared: prepareFakeComparison(target, undefined, fakeSecondRepository),
      requestedAt: Date.now(),
      changeContextProvided: false,
      cancelledAt: null,
      pinnedState: "understandingRepository",
    });
  }

  private findActiveRun(path: string): FakeRun | undefined {
    return [...this.runs.values()].find(
      (run) => run.path === path && !this.isTerminal(run),
    );
  }

  private findRun(runId: string): FakeRun {
    const run = this.runs.get(runId);
    if (run === undefined) {
      throw this.operationError("NotFound", analysisErrorCodes.unknownRun);
    }
    return run;
  }

  private isTerminal(run: FakeRun): boolean {
    const state = this.stateOf(run);
    return (
      this.isCompletedState(state) ||
      state === "cancelled" ||
      state === "failed" ||
      state === "interrupted"
    );
  }

  private isCompletedState(state: AnalysisRunState): boolean {
    return state === "completed" || state === "completedWithLimitations";
  }

  private stateOf(run: FakeRun): AnalysisRunState {
    if (run.terminalState !== undefined) {
      return run.terminalState;
    }
    if (run.cancelledAt !== null) {
      return "cancelled";
    }
    if (run.pinnedState !== undefined) {
      return run.pinnedState;
    }
    if (this.fakeRunOutcome !== null) {
      return Date.now() - run.requestedAt >= outcomeDurationMs
        ? this.fakeRunOutcome
        : (this.fakeStage ?? "capturing");
    }
    if (this.fakeStage !== null) {
      return this.fakeStage;
    }
    const stageIndex = Math.floor(
      (Date.now() - run.requestedAt) / stageDurationMs,
    );
    return (
      ANALYSIS_ACTIVE_STAGE_ORDER[stageIndex] ??
      this.scenario?.completionState ??
      "completed"
    );
  }

  private summarize(run: FakeRun): AnalysisRunSummary {
    const state = this.stateOf(run);
    const captureStartedAt = run.requestedAt;
    const captureEndsAt = run.requestedAt + stageDurationMs;
    const isOutcomeReached =
      run.cancelledAt === null &&
      this.fakeRunOutcome !== null &&
      Date.now() - run.requestedAt >= outcomeDurationMs;
    const capturedAt = this.resolveCapturedAt(
      run,
      captureEndsAt,
      isOutcomeReached,
    );
    const isCompleted = this.isCompletedState(state);
    const terminalAt =
      run.cancelledAt ??
      run.terminalAt ??
      (isOutcomeReached
        ? run.requestedAt + outcomeDurationMs
        : run.requestedAt +
          stageDurationMs * ANALYSIS_ACTIVE_STAGE_ORDER.length);

    const repository = this.repositoryForPath(run.path);
    const analyzedSource = run.prepared.source;
    return {
      runId: run.runId,
      state,
      repository: {
        repositoryId: this.repositoryIdForPath(run.path),
        displayName: repository.name,
        canonicalPath: run.path,
        head: analyzedSource?.revision ?? run.prepared.repository.head.revision,
      },
      comparison: {
        target: run.prepared.target.fullName,
        targetRevision: run.prepared.target.revision,
        freshnessToken: run.prepared.freshnessToken,
        ...(analyzedSource === undefined
          ? {}
          : { source: analyzedSource.fullName }),
      },
      requestedAt: run.requestedAt,
      captureStartedAt,
      capturedAt,
      snapshotId: capturedAt === null ? null : `fake-snapshot-${run.runId}`,
      cancellationRequested:
        run.cancelledAt !== null || (isOutcomeReached && state === "cancelled"),
      changeContextProvided:
        this.scenario?.changeContextProvided ?? run.changeContextProvided,
      facts: this.resolveFacts(run, state, capturedAt, isOutcomeReached),
      terminal:
        state === "completed"
          ? { kind: "completed", terminalAt }
          : state === "completedWithLimitations"
            ? {
                kind: "completedWithLimitations",
                terminalAt,
                limitationCount: this.readingModel().limitations.length,
              }
            : state === "cancelled"
              ? { kind: "cancelled", terminalAt }
              : state === "failed"
                ? {
                    kind: "failed",
                    failureCode:
                      run.failureCode ?? "analysis.providerUnavailable",
                    terminalAt,
                  }
                : null,
      interruptedAt: state === "interrupted" ? terminalAt : null,
      interruptionReason: state === "interrupted" ? "engineStopped" : null,
      readingModel: isCompleted ? this.readingModel() : null,
      validationRemovals: isCompleted
        ? (this.scenario?.validationRemovals ?? [])
        : null,
    };
  }

  private resolveCapturedAt(
    run: FakeRun,
    captureEndsAt: number,
    isOutcomeReached: boolean,
  ): number | null {
    if (this.fakeStage !== null) {
      return this.fakeStage === "capturing" ? null : run.requestedAt + 100;
    }
    if (isOutcomeReached) {
      return run.requestedAt + 100;
    }
    return (run.cancelledAt ?? Date.now()) < captureEndsAt
      ? null
      : captureEndsAt;
  }

  private resolveFacts(
    run: FakeRun,
    state: AnalysisRunState,
    capturedAt: number | null,
    isOutcomeReached: boolean,
  ): readonly AnalysisFact[] {
    if (capturedAt === null) {
      return [];
    }
    const baseFacts = this.baseFacts(run);
    if (this.fakeStage !== null) {
      return this.factsForStage(run, this.fakeStage, baseFacts);
    }
    if (isOutcomeReached) {
      return this.factsForStage(run, "understandingRepository", baseFacts);
    }
    if (state === "cancelled" && run.cancelledAt !== null) {
      const stageAtCancel =
        ANALYSIS_ACTIVE_STAGE_ORDER[
          Math.floor((run.cancelledAt - run.requestedAt) / stageDurationMs)
        ] ?? "validatingAndPublishing";
      return this.factsForStage(run, stageAtCancel, baseFacts);
    }
    if (isActiveStage(state)) {
      return this.factsForStage(run, state, baseFacts);
    }
    return this.scenario !== null ? this.scenario.facts : baseFacts;
  }

  private baseFacts(run: FakeRun): readonly AnalysisFact[] {
    if (this.scenario !== null) {
      return this.scenario.facts;
    }
    return [
      {
        kind: "changedFilesCaptured",
        count: run.prepared.changedFileTotal,
        detail: null,
      },
      {
        kind: "excludedUncommittedFiles",
        count: run.prepared.uncommittedFileTotal,
        detail: "Uncommitted work is not part of the analysis.",
      },
    ];
  }

  private factsForStage(
    run: FakeRun,
    stage: AnalysisActiveStage,
    baseFacts: readonly AnalysisFact[],
  ): readonly AnalysisFact[] {
    if (stage === "capturing") {
      return [];
    }
    const findOrDefault = (
      kind: string,
      fallback: AnalysisFact,
    ): AnalysisFact => baseFacts.find((fact) => fact.kind === kind) ?? fallback;

    const understandingRepositoryFacts: readonly AnalysisFact[] = [
      findOrDefault("changedFilesCaptured", {
        kind: "changedFilesCaptured",
        count: run.prepared.changedFileTotal,
        detail: null,
      }),
      findOrDefault("excludedUncommittedFiles", {
        kind: "excludedUncommittedFiles",
        count: run.prepared.uncommittedFileTotal,
        detail: "Uncommitted work is not part of the analysis.",
      }),
      findOrDefault("repositoryStackDetected", {
        kind: "repositoryStackDetected",
        count: 2,
        detail: ".NET 10 · xUnit · TypeScript",
      }),
    ];
    if (stage === "understandingRepository") {
      return understandingRepositoryFacts;
    }

    const collectingEvidenceFacts: readonly AnalysisFact[] = [
      ...understandingRepositoryFacts,
      findOrDefault("changedSymbolsExtracted", {
        kind: "changedSymbolsExtracted",
        count: 14,
        detail: "14 declarations across 6 files (C#)",
      }),
      findOrDefault("correspondenceCandidates", {
        kind: "correspondenceCandidates",
        count: 8,
        detail: null,
      }),
    ];
    if (stage === "collectingEvidence") {
      return collectingEvidenceFacts;
    }

    const connectingEvidenceFacts: readonly AnalysisFact[] = [
      ...collectingEvidenceFacts,
      findOrDefault("relatedTestsLinked", {
        kind: "relatedTestsLinked",
        count: 12,
        detail: "12 tests across 4 files (static)",
      }),
      findOrDefault("disclosedEvidenceNodes", {
        kind: "disclosedEvidenceNodes",
        count: 14,
        detail: null,
      }),
    ];
    if (stage === "connectingEvidence" || stage === "assemblingStory") {
      return connectingEvidenceFacts;
    }

    return [
      ...connectingEvidenceFacts,
      findOrDefault("validationRemovals", {
        kind: "validationRemovals",
        count: 0,
        detail: null,
      }),
    ];
  }

  private readingModel(): ReadingModel {
    const model = this.scenario?.readingModel ?? fakeReadingModel;
    return this.reviewFailureReason === null
      ? model
      : {
          ...model,
          findings: [],
          review: {
            status: "failed",
            recommendation: null,
            withheldCount: 0,
            failureReason: this.reviewFailureReason,
          },
        };
  }

  private listChangedFiles(runId: string): AnalysisListChangedFilesResult {
    this.findCompletedRun(runId);
    if (this.scenario !== null) return { files: this.scenario.changedFiles };
    return {
      files: fakeFiles
        .filter((file) => file.status !== "unchanged")
        .map((file) => ({
          path: file.path,
          previousPath: file.previousPath,
          status: file.status as Exclude<FakeFile["status"], "unchanged">,
          withheld: file.withheld,
          kind: classifyFakeChangedFileKind(file.path),
        })),
    };
  }

  private getFileContent(
    runId: string,
    path: string,
    side: ReadingSide,
  ): AnalysisFileContent {
    this.findCompletedRun(runId);
    if (this.scenario !== null) {
      if (this.scenario.files !== undefined) {
        const resolved = resolveFromScenarioFiles(
          this.scenario.files,
          path,
          side,
        );
        if (resolved !== null) return resolved;
      }
      const content = composeScenarioFileContent(
        this.scenario.readingModel,
        this.scenario.changedFiles,
        path,
        side,
      );
      if (content === null) {
        throw this.operationError("NotFound", analysisErrorCodes.fileNotInRun);
      }
      return content;
    }
    const file = fakeFiles.find(
      (item) =>
        item.path === path || (side === "before" && item.previousPath === path),
    );
    if (file === undefined) {
      throw this.operationError("NotFound", analysisErrorCodes.fileNotInRun);
    }
    const content = side === "before" ? file.before : file.after;
    const isAvailableAfter = side === "after" && content.state === "available";
    return {
      path: file.path,
      previousPath: file.previousPath,
      status: file.status,
      side,
      state: content.state,
      text: content.text,
      redactedLineCount: content.redactedLineCount,
      changedLines: isAvailableAfter ? file.changedLines : null,
      exceededAnalysisBlobLimit: content.exceededAnalysisBlobLimit,
    };
  }

  private findCompletedRun(runId: string): FakeRun {
    const run = this.findRun(runId);
    if (!this.isCompletedState(this.stateOf(run))) {
      throw this.operationError("Conflict", analysisErrorCodes.runNotCompleted);
    }
    return run;
  }

  private operationError(type: string, code: string) {
    return {
      kind: "operation",
      requestId: `fake-request-${code}`,
      errors: [{ type, code, message: `The fake engine reported ${code}.` }],
    };
  }
}

function isActiveStage(state: AnalysisRunState): state is AnalysisActiveStage {
  return (ANALYSIS_ACTIVE_STAGE_ORDER as readonly string[]).includes(state);
}

function resolveFromScenarioFiles(
  files: readonly FakeFile[],
  path: string,
  side: ReadingSide,
): AnalysisFileContent | null {
  const file = files.find(
    (item) =>
      item.path === path || (side === "before" && item.previousPath === path),
  );
  if (file === undefined) return null;
  const content = side === "before" ? file.before : file.after;
  const isAvailableAfter = side === "after" && content.state === "available";
  return {
    path: file.path,
    previousPath: file.previousPath,
    status: file.status,
    side,
    state: content.state,
    text: content.text,
    redactedLineCount: content.redactedLineCount,
    changedLines: isAvailableAfter ? file.changedLines : null,
    exceededAnalysisBlobLimit: content.exceededAnalysisBlobLimit,
  };
}
