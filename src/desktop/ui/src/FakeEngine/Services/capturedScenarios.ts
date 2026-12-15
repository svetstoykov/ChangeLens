import type { FakeCapturedRun } from "../Models/FakeCapturedRun";
import type { FakeScenario } from "../Models/FakeScenario";
import { classifyFakeChangedFileKind } from "./classifyFakeChangedFileKind";
// pallets/flask at dcbede0cb00df32e7f1895e19e37d5f40a75d1f6 (BSD-3-Clause)
import flaskAutoescape from "../Fixtures/flaskAutoescape.json";
// pallets/flask at a38dcd5e2bed1bcf2c1fc319fa9c3bc35e360fe0 (BSD-3-Clause)
import flaskFindings from "../Fixtures/flaskFindings.json";
// gin-gonic/gin at 3fe928994b7ba7ed16b0c5114ca82a9dafa7a974 (MIT)
import ginCritical from "../Fixtures/ginCritical.json";
// gin-gonic/gin at b1f77cf536154f67e3332fc5d0965b891be86606 (MIT)
import ginQueryMethod from "../Fixtures/ginQueryMethod.json";
// sindresorhus/ky at 0d59458a0a58e1c3d7c6db0ab17ed5c7cd671e47 (MIT)
import kyMaxResponse from "../Fixtures/kyMaxResponse.json";
// ChangeLens mixed-change-live synthetic fixture repository at 5dc9aab28149687311ff688204c6d5165803aaeb
import mixedChangeStatuses from "../Fixtures/mixedChangeStatuses.json";
// reactiveui/refit at 8cea3f1cfebe6dca0fb78e6b2464b29666d2be4f (MIT)
import refit2263 from "../Fixtures/refit2263.json";
// tauri-apps/tauri at 990f77eb2f16b431dd5fd8b1059e6112647cca7a (Apache-2.0 / MIT)
import tauriLimitations from "../Fixtures/tauriLimitations.json";

function toScenario(captured: FakeCapturedRun): FakeScenario {
  return {
    completionState: "completed",
    readingModel: captured.readingModel,
    changedFiles: captured.changedFiles.map((file) => ({
      ...file,
      kind: file.kind ?? classifyFakeChangedFileKind(file.path),
    })),
    facts: captured.facts,
    validationRemovals: captured.validationRemovals,
    changeContextProvided: false,
  };
}

export const capturedScenarios: Readonly<Record<string, FakeScenario>> = {
  "real-flask-autoescape": toScenario(flaskAutoescape as FakeCapturedRun),
  "real-flask-findings": toScenario(flaskFindings as FakeCapturedRun),
  "real-gin-critical": toScenario(ginCritical as FakeCapturedRun),
  "real-gin-query-method": toScenario(ginQueryMethod as FakeCapturedRun),
  "real-ky-multi-area": toScenario(kyMaxResponse as FakeCapturedRun),
  "real-mixed-change-statuses": toScenario(
    mixedChangeStatuses as FakeCapturedRun,
  ),
  "real-refit-2263": toScenario(refit2263 as FakeCapturedRun),
  "real-tauri-limitations": toScenario(tauriLimitations as FakeCapturedRun),
};
