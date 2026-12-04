import { mockIPC } from "@tauri-apps/api/mocks";
import {
  ANALYSIS_ACTIVE_STAGE_ORDER,
  type AnalysisActiveStage,
} from "../../Analysis/Models/AnalysisRunState";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import "../Models/FakeEditorLinksHandle";
import { FakeEngine, type FakeRunOutcome } from "./FakeEngine";
import { findFakeScenario } from "./fakeScenarios";

const fakeRunOutcomes: readonly FakeRunOutcome[] = [
  "failed",
  "interrupted",
  "cancelled",
];

/**
 * Routes every Tauri `invoke` call to an in-memory fake engine. The
 * `fakeFail` query parameter takes a comma-separated list of command names
 * that reject, for example `?fakeFail=analysis_start,repository_open`. The
 * `fakeReviewFailure` query parameter names a review failure reason, for
 * example `?fakeReviewFailure=timeout`, and makes every completed run report
 * a failed review with that reason. The `fakeScenario` query parameter names
 * the completed-run shape, for example `?fakeScenario=findings` or
 * `?fakeScenario=real-refit-2263`; the names are listed in `fakeScenarios.ts`.
 * The `fakeStage` query parameter pins active runs at a single active stage,
 * and `fakeRunOutcome` terminates started runs rapidly in `failed`,
 * `interrupted`, or `cancelled`.
 */
export function installFakeEngine(): void {
  const params = new URLSearchParams(window.location.search);
  const failingCommands = new Set(
    (params.get("fakeFail") ?? "")
      .split(",")
      .map((command) => command.trim())
      .filter((command) => command.length > 0),
  );
  const reviewFailureReason = params.get(
    "fakeReviewFailure",
  ) as ReadingReviewFailureReason | null;
  const scenario = findFakeScenario(params.get("fakeScenario"));
  const fakeStage = parseFakeStage(params.get("fakeStage"));
  const fakeRunOutcome = parseFakeRunOutcome(params.get("fakeRunOutcome"));
  const engine = new FakeEngine(
    failingCommands,
    reviewFailureReason,
    scenario,
    fakeStage,
    fakeRunOutcome,
  );

  mockIPC((command, args) => engine.handle(command, args));
  installClipboardRecorder(engine);
  window.__changelensFakeEditorLinks = {
    getCalls: () => engine.getEditorLinkCalls(),
    clearCalls: () => engine.clearEditorLinkCalls(),
  };
}

function installClipboardRecorder(engine: FakeEngine): void {
  const existingClipboard = navigator.clipboard;
  const originalWriteText =
    existingClipboard !== undefined &&
    typeof existingClipboard.writeText === "function"
      ? existingClipboard.writeText.bind(existingClipboard)
      : null;

  const writeText = async (text: string): Promise<void> => {
    engine.recordCopyPathLine(text);
    if (originalWriteText !== null) {
      try {
        await originalWriteText(text);
      } catch {
        // Headless browsers may deny clipboard writes without a gesture or permission.
      }
    }
  };

  if (existingClipboard !== undefined) {
    try {
      Object.defineProperty(existingClipboard, "writeText", {
        configurable: true,
        writable: true,
        value: writeText,
      });
      return;
    } catch {
      // Fall through if the clipboard object prevents redefining writeText.
    }
  }

  Object.defineProperty(navigator, "clipboard", {
    configurable: true,
    value: {
      writeText,
    },
  });
}

function parseFakeStage(value: string | null): AnalysisActiveStage | null {
  if (value === null || value.length === 0) return null;
  if ((ANALYSIS_ACTIVE_STAGE_ORDER as readonly string[]).includes(value)) {
    return value as AnalysisActiveStage;
  }
  throw new Error(
    `Unknown fakeStage "${value}". Known: ${ANALYSIS_ACTIVE_STAGE_ORDER.join(", ")}.`,
  );
}

function parseFakeRunOutcome(value: string | null): FakeRunOutcome | null {
  if (value === null || value.length === 0) return null;
  if ((fakeRunOutcomes as readonly string[]).includes(value)) {
    return value as FakeRunOutcome;
  }
  throw new Error(
    `Unknown fakeRunOutcome "${value}". Known: ${fakeRunOutcomes.join(", ")}.`,
  );
}
