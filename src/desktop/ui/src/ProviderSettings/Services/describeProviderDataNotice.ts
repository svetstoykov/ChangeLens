import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import { providerLabel } from "../Constants/providerCatalog";

export function describeProviderDataNotice(
  profile: ProviderProfileSummary,
): string {
  if (profile.provider === "local") {
    const port = profile.port ?? "<port>";
    return `ChangeLens sends selected evidence to 127.0.0.1:${port}. Check whether your server forwards requests elsewhere.`;
  }

  const label = providerLabel(profile.provider);
  const base = `Start analysis sends selected code, changes, file paths and related evidence to ${label} for ${profile.model}. ChangeLens filters restricted content and suspected secrets. Check your repository policy before continuing. Provider charges and data policies apply.`;
  return profile.provider === "openrouter" || profile.provider === "opencode"
    ? `${base} ${label} routes requests to an upstream provider.`
    : base;
}
