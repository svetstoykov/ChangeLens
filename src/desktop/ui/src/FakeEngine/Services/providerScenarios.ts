import type { FakeProviderScenario } from "../Models/FakeProviderScenario";
import { defaultFakeProviderProfile } from "./fakeProviderData";

const openRouterProfile = {
  ...defaultFakeProviderProfile,
  revision: "rev-fake-openrouter-01",
  provider: "openrouter",
  model: "openrouter/auto",
  contextWindowTokens: 2000000,
  maxOutputTokens: 2000000,
  inputLimitTokens: undefined,
  destination: "https://openrouter.ai/api/v1",
} as const;

const localProfile = {
  revision: "rev-fake-local-01",
  provider: "local",
  connection: "local",
  model: "qwen3.5-plus",
  contextWindowTokens: 262144,
  maxOutputTokens: 65536,
  port: 11434,
  keySaved: false,
  destination: "http://127.0.0.1:11434/v1",
} as const;

const scenarios: readonly FakeProviderScenario[] = [
  { name: "absent", initial: "absent" },
  { name: "empty", initial: "absent" },
  { name: "configured", initial: "configured" },
  { name: "default", initial: "configured" },
  { name: "catalog", initial: "absent" },
  { name: "manual-limits", initial: "absent" },
  {
    name: "stale-model-list",
    initial: "absent",
    delayedProvider: "openai",
    delayedModelsMs: 3500,
  },
  {
    name: "unreadable",
    initial: "unreadable",
    recoveryRevision: "rev-fake-recovery-01",
  },
  { name: "storage-failure", initial: "storageFailed" },
  {
    name: "stale-start",
    initial: "configured",
    staleRevisionOnStart: true,
  },
  {
    name: "replacement-failed",
    initial: "configured",
    testFailureCode: "providerSettings.test.badCredentials",
  },
  {
    // Also seeds an active run on a second repository so Setup can be seen in
    // its read-only busy state after navigating back from that run.
    name: "busy",
    initial: "configured",
    busy: true,
  },
  {
    name: "lost-save-reply",
    initial: "absent",
    lostSaveReply: true,
  },
  {
    name: "lost-remove-reply",
    initial: "configured",
    lostRemoveReply: true,
  },
  {
    name: "local",
    initial: "configured",
    profile: localProfile,
  },
  {
    name: "openrouter",
    initial: "configured",
    profile: openRouterProfile,
  },
];

const scenarioByName: Readonly<Record<string, FakeProviderScenario>> =
  Object.fromEntries(scenarios.map((scenario) => [scenario.name, scenario]));

export const defaultFakeProviderScenario: FakeProviderScenario = {
  name: "default",
  initial: "configured",
  profile: defaultFakeProviderProfile,
};

/**
 * Returns the named provider scenario, the default configured scenario when no
 * name is given, or throws for a name that matches none.
 */
export function findFakeProviderScenario(
  name: string | null,
): FakeProviderScenario {
  if (name === null || name.length === 0) {
    return defaultFakeProviderScenario;
  }
  const scenario = scenarioByName[name];
  if (scenario === undefined) {
    throw new Error(
      `Unknown fakeProvider "${name}". Known: ${Object.keys(scenarioByName).join(", ")}.`,
    );
  }
  return scenario;
}
