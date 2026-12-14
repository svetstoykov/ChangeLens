export const providerIds = [
  "openai",
  "anthropic",
  "gemini",
  "deepseek",
  "openrouter",
  "opencode",
  "local",
] as const;

export type ProviderId = (typeof providerIds)[number];
