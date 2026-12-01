import type { FakeCapturedRun } from "../Models/FakeCapturedRun";
import type { FakeScenario } from "../Models/FakeScenario";
// pallets/flask at dcbede0cb00df32e7f1895e19e37d5f40a75d1f6 (BSD-3-Clause)
import flaskAutoescape from "../Fixtures/flaskAutoescape.json";
// gin-gonic/gin at b1f77cf536154f67e3332fc5d0965b891be86606 (MIT)
import ginQueryMethod from "../Fixtures/ginQueryMethod.json";
// reactiveui/refit at 8cea3f1cfebe6dca0fb78e6b2464b29666d2be4f (MIT)
import refit2263 from "../Fixtures/refit2263.json";

function toScenario(captured: FakeCapturedRun): FakeScenario {
  return {
    completionState: "completed",
    readingModel: captured.readingModel,
    changedFiles: captured.changedFiles,
    facts: captured.facts,
    validationRemovals: captured.validationRemovals,
    changeContextProvided: false,
  };
}

export const capturedScenarios: Readonly<Record<string, FakeScenario>> = {
  "real-flask-autoescape": toScenario(flaskAutoescape as FakeCapturedRun),
  "real-gin-query-method": toScenario(ginQueryMethod as FakeCapturedRun),
  "real-refit-2263": toScenario(refit2263 as FakeCapturedRun),
};
