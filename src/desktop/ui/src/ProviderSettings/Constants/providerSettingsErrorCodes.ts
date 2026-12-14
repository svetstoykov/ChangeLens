export const providerSettingsErrorCodes = {
  busy: "providerSettings.busy",
  staleRevision: "providerSettings.staleRevision",
  invalidProfile: "providerSettings.invalidProfile",
  storageFailed: "providerSettings.storageFailed",
  notConfigured: "providerSettings.notConfigured",
  unreadable: "providerSettings.unreadable",
  invalidProvider: "providerSettings.invalidProvider",
  testBadCredentials: "providerSettings.test.badCredentials",
  testModelUnavailable: "providerSettings.test.modelUnavailable",
  testInvalidResponse: "providerSettings.test.invalidResponse",
  testRateLimited: "providerSettings.test.rateLimited",
  testTimedOut: "providerSettings.test.timedOut",
  testUnreachable: "providerSettings.test.unreachable",
  testRequestFailed: "providerSettings.test.requestFailed",
} as const;

export function isProviderSettingsErrorCode(code: string | undefined): boolean {
  return code !== undefined && code.startsWith("providerSettings.");
}
