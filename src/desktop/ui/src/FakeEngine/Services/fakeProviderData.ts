import type { ProviderModelsResult } from "../../ProviderSettings/Models/ProviderModelsResult";
import type { ProviderProfileSummary } from "../../ProviderSettings/Models/ProviderProfileSummary";
import type { ProviderId } from "../../ProviderSettings/Models/ProviderId";

export const defaultFakeProviderProfile: ProviderProfileSummary = {
  revision: "rev-fake-openai-01",
  provider: "openai",
  connection: "apiKey",
  model: "gpt-5.4-mini",
  contextWindowTokens: 400000,
  maxOutputTokens: 128000,
  inputLimitTokens: 272000,
  keySaved: true,
  destination: "https://api.openai.com/v1",
};

export const fakeProviderCatalog: Readonly<
  Record<ProviderId, ProviderModelsResult>
> = {
  openai: {
    manualEntryAllowed: true,
    models: [
      {
        id: "gpt-5.6-sol",
        displayName: "GPT-5.6 Sol",
        contextWindowTokens: 1050000,
        maxOutputTokens: 128000,
        inputLimitTokens: 922000,
      },
      {
        id: "gpt-5.4-mini",
        displayName: "GPT-5.4 mini",
        contextWindowTokens: 400000,
        maxOutputTokens: 128000,
        inputLimitTokens: 272000,
      },
      {
        id: "gpt-4.1-mini",
        displayName: "GPT-4.1 mini",
        contextWindowTokens: 1047576,
        maxOutputTokens: 32768,
      },
    ],
  },
  anthropic: {
    manualEntryAllowed: true,
    models: [
      {
        id: "claude-sonnet-5",
        displayName: "Claude Sonnet 5",
        contextWindowTokens: 1000000,
        maxOutputTokens: 128000,
      },
      {
        id: "claude-haiku-4-5",
        displayName: "Claude Haiku 4.5",
        contextWindowTokens: 200000,
        maxOutputTokens: 64000,
      },
    ],
  },
  gemini: {
    manualEntryAllowed: true,
    models: [
      {
        id: "gemini-3.5-flash",
        displayName: "Gemini 3.5 Flash",
        contextWindowTokens: 1048576,
        maxOutputTokens: 65536,
      },
      {
        id: "gemini-2.5-pro",
        displayName: "Gemini 2.5 Pro",
        contextWindowTokens: 1048576,
        maxOutputTokens: 65536,
      },
    ],
  },
  deepseek: {
    manualEntryAllowed: true,
    models: [
      {
        id: "deepseek-v4-flash",
        displayName: "DeepSeek V4 Flash",
        contextWindowTokens: 1048576,
        maxOutputTokens: 393216,
      },
      {
        id: "deepseek-v4-pro",
        displayName: "DeepSeek V4 Pro",
        contextWindowTokens: 1048576,
        maxOutputTokens: 393216,
      },
    ],
  },
  openrouter: {
    manualEntryAllowed: true,
    models: [
      {
        id: "openrouter/auto",
        displayName: "Auto Router",
        contextWindowTokens: 2000000,
        maxOutputTokens: 2000000,
      },
      {
        id: "anthropic/claude-sonnet-5",
        displayName: "Claude Sonnet 5",
        contextWindowTokens: 1000000,
        maxOutputTokens: 128000,
      },
    ],
  },
  opencode: {
    manualEntryAllowed: false,
    models: [
      {
        id: "claude-sonnet-5",
        displayName: "Claude Sonnet 5",
        contextWindowTokens: 1000000,
        maxOutputTokens: 128000,
      },
      {
        id: "gpt-5.1",
        displayName: "GPT-5.1",
        contextWindowTokens: 400000,
        maxOutputTokens: 128000,
        inputLimitTokens: 272000,
      },
    ],
  },
  local: {
    manualEntryAllowed: true,
    models: [],
  },
};
