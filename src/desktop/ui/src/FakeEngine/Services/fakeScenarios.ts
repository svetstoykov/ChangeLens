import type { FakeScenario } from "../Models/FakeScenario";
import { capturedScenarios } from "./capturedScenarios";
import { syntheticScenarios } from "./syntheticScenarios";

const fakeScenarios: Readonly<Record<string, FakeScenario>> = {
  ...syntheticScenarios,
  ...capturedScenarios,
};

/**
 * Returns the named scenario, or null when no name is given. Throws for a
 * name that matches no scenario so a typo in the URL is not silently ignored.
 */
export function findFakeScenario(name: string | null): FakeScenario | null {
  if (name === null) return null;
  const scenario = fakeScenarios[name];
  if (scenario === undefined) {
    throw new Error(
      `Unknown fakeScenario "${name}". Known: ${Object.keys(fakeScenarios).join(", ")}.`,
    );
  }
  return scenario;
}
