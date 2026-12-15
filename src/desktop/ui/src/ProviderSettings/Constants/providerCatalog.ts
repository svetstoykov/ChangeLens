import type { ProviderConnection } from "../Models/ProviderConnection";
import type { ProviderId } from "../Models/ProviderId";

export interface ProviderDefinition {
  readonly id: ProviderId;
  readonly label: string;
  readonly connection: ProviderConnection;
  readonly destination: string;
  readonly keyNote: string | null;
}

export const providerDefinitions: readonly ProviderDefinition[] = [
  {
    id: "openai",
    label: "OpenAI",
    connection: "apiKey",
    destination: "https://api.openai.com/v1",
    keyNote: null,
  },
  {
    id: "anthropic",
    label: "Anthropic (Claude)",
    connection: "apiKey",
    destination: "https://api.anthropic.com/v1",
    keyNote:
      "Use an Anthropic API key. A Claude subscription does not provide access here.",
  },
  {
    id: "gemini",
    label: "Google Gemini",
    connection: "apiKey",
    destination: "https://generativelanguage.googleapis.com/v1beta/openai",
    keyNote: null,
  },
  {
    id: "deepseek",
    label: "DeepSeek",
    connection: "apiKey",
    destination: "https://api.deepseek.com/v1",
    keyNote: null,
  },
  {
    id: "openrouter",
    label: "OpenRouter",
    connection: "apiKey",
    destination: "https://openrouter.ai/api/v1",
    keyNote: null,
  },
  {
    id: "opencode",
    label: "OpenCode Zen",
    connection: "apiKey",
    destination: "https://opencode.ai/inference/openai/v1",
    keyNote: "Use an OpenCode Console key.",
  },
  {
    id: "local",
    label: "Local",
    connection: "local",
    destination: "http://127.0.0.1:<port>/v1",
    keyNote: null,
  },
];

export const geminiCreditsAddress =
  "https://aistudio.google.com/docs/google-ai-plans#claim-api-credits";

export const geminiCreditsNote =
  "Eligible Google AI Pro and Ultra subscribers can apply Google AI credits to the billing account behind their paid Gemini API key. Usage beyond those credits can be charged, and a successful test cannot verify the credit balance.";

const providerDefinitionById: Readonly<Record<ProviderId, ProviderDefinition>> =
  Object.fromEntries(
    providerDefinitions.map((definition) => [definition.id, definition]),
  ) as Readonly<Record<ProviderId, ProviderDefinition>>;

export function providerDefinition(provider: ProviderId): ProviderDefinition {
  return providerDefinitionById[provider];
}

export function providerLabel(provider: ProviderId): string {
  return providerDefinition(provider).label;
}

export function providerDestination(
  provider: ProviderId,
  port: number | null,
): string {
  if (provider !== "local") {
    return providerDefinition(provider).destination;
  }
  return port === null
    ? providerDefinition("local").destination
    : `http://127.0.0.1:${port}/v1`;
}
