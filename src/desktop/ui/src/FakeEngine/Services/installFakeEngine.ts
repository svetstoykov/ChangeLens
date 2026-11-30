import { mockIPC } from "@tauri-apps/api/mocks";
import type { ReadingReviewFailureReason } from "../../Analysis/Models/ReadingReviewFailureReason";
import { FakeEngine } from "./FakeEngine";

/**
 * Routes every Tauri `invoke` call to an in-memory fake engine. The
 * `fakeFail` query parameter takes a comma-separated list of command names
 * that reject, for example `?fakeFail=analysis_start,repository_open`. The
 * `fakeReviewFailure` query parameter names a review failure reason, for
 * example `?fakeReviewFailure=timeout`, and makes every completed run report
 * a failed review with that reason.
 */
export function installFakeEngine(): void {
  const failingCommands = new Set(
    (new URLSearchParams(window.location.search).get("fakeFail") ?? "")
      .split(",")
      .map((command) => command.trim())
      .filter((command) => command.length > 0),
  );
  const reviewFailureReason = new URLSearchParams(window.location.search).get(
    "fakeReviewFailure",
  ) as ReadingReviewFailureReason | null;
  const engine = new FakeEngine(failingCommands, reviewFailureReason);

  mockIPC((command, args) => engine.handle(command, args));
}
