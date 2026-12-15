import { providerSettingsErrorCodes } from "../Constants/providerSettingsErrorCodes";

export interface ProviderTestFailureCopy {
  readonly title: string;
  readonly message: string;
}

const generalFailureCopy: ProviderTestFailureCopy = {
  title: "Provider test failed",
  message:
    "The connection test did not pass. Check the provider, model, limits, and credentials, then try again.",
};

const copyByCode: Readonly<Record<string, ProviderTestFailureCopy>> = {
  [providerSettingsErrorCodes.testBadCredentials]: {
    title: "Provider rejected the API key",
    message: "Check that the key belongs to this provider and try again.",
  },
  [providerSettingsErrorCodes.testModelUnavailable]: {
    title: "Model unavailable",
    message:
      "The provider did not find the selected model. Check the model ID or choose another model.",
  },
  [providerSettingsErrorCodes.testInvalidResponse]: {
    title: "Unreadable provider response",
    message:
      "The provider replied with something ChangeLens could not verify. Try again or choose another model.",
  },
  [providerSettingsErrorCodes.testRateLimited]: {
    title: "Provider rate limit",
    message:
      "The provider rate-limited the test. Wait briefly, then try again.",
  },
  [providerSettingsErrorCodes.testTimedOut]: {
    title: "Provider timed out",
    message:
      "The provider did not answer before the test deadline. Try again or check the destination.",
  },
  [providerSettingsErrorCodes.testUnreachable]: {
    title: "Provider unreachable",
    message:
      "ChangeLens could not reach the provider. Check the destination, your network, or the local server.",
  },
  [providerSettingsErrorCodes.testRequestFailed]: {
    title: "Provider request failed",
    message:
      "The request to the provider failed. Check the destination, credentials, and provider status, then try again.",
  },
  [providerSettingsErrorCodes.invalidProfile]: {
    title: "Check the provider settings",
    message:
      "The provider, model, limits, or key did not pass validation. Correct the fields and try again.",
  },
  [providerSettingsErrorCodes.busy]: {
    title: "Analysis in progress",
    message:
      "Provider settings can be edited when the analysis finishes. Close this dialog and try again later.",
  },
  [providerSettingsErrorCodes.staleRevision]: {
    title: "Saved settings changed",
    message:
      "The saved provider changed while this dialog was open. Close it, review the provider shown in Setup, and edit again.",
  },
  [providerSettingsErrorCodes.storageFailed]: {
    title: "Provider settings could not be saved",
    message: "The settings could not be written. Try again in a moment.",
  },
  [providerSettingsErrorCodes.notConfigured]: {
    title: "No provider configured",
    message: "Choose a provider and save it before starting an analysis.",
  },
  [providerSettingsErrorCodes.unreadable]: {
    title: "Provider settings cannot be read",
    message:
      "The saved settings cannot be read. Replace or remove them in Setup.",
  },
};

export function describeProviderTestFailure(
  code: string | undefined,
): ProviderTestFailureCopy {
  return (
    (code !== undefined ? copyByCode[code] : undefined) ?? generalFailureCopy
  );
}

export type ProviderFailureField =
  | "provider"
  | "model"
  | "contextWindow"
  | "maxOutput"
  | "port"
  | "apiKey"
  | null;

export function providerFailureField(
  code: string | undefined,
): ProviderFailureField {
  if (code === providerSettingsErrorCodes.testBadCredentials) {
    return "apiKey";
  }
  if (code === providerSettingsErrorCodes.testModelUnavailable) {
    return "model";
  }
  return null;
}
