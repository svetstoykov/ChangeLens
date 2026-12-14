export interface AnalysisFailureCopy {
  readonly summary: string;
  readonly nextStep: string;
}

const failureCopyByCode: Readonly<Record<string, AnalysisFailureCopy>> = {
  "analysis.providerUnavailable": {
    summary: "The configured AI provider is currently unavailable.",
    nextStep:
      "Wait a moment and retry, or check your provider endpoint and network connection.",
  },
  "modelCompletion.providerUnavailable": {
    summary: "The configured AI provider is currently unavailable.",
    nextStep:
      "Wait a moment and retry, or check your provider endpoint and network connection.",
  },
  "modelCompletion.notConfigured": {
    summary: "No AI provider is configured for analysis.",
    nextStep:
      "Configure a provider and API key in your local ChangeLens settings, then retry.",
  },
  "modelCompletion.unauthorized": {
    summary: "The AI provider rejected the configured credentials.",
    nextStep: "Verify your local API key file, then retry the analysis.",
  },
  "modelCompletion.rateLimited": {
    summary: "The AI provider rate-limited this analysis request.",
    nextStep: "Wait briefly and retry.",
  },
  "modelCompletion.timeout": {
    summary: "The AI provider request timed out before finishing.",
    nextStep:
      "Retry the run. For very large changes, check provider latency or try a closer baseline.",
  },
  "modelCompletion.requestFailed": {
    summary: "The request to the AI provider failed.",
    nextStep: "Check your network connection and provider status, then retry.",
  },
  "modelCompletion.malformedResponse": {
    summary: "The AI provider returned a response ChangeLens could not read.",
    nextStep:
      "Retry the run. If it persists, verify your configured model supports structured JSON output.",
  },
  "modelCompletion.emptyReply": {
    summary: "The AI provider returned an empty response.",
    nextStep: "Retry the analysis run.",
  },
  "analysis.curatorOutputUnreadable": {
    summary: "The AI provider returned an unreadable analysis draft.",
    nextStep:
      "Retry the run. If it repeats, check your configured model and output limits.",
  },
  "analysis.staleAtCapture": {
    summary:
      "The repository changed before ChangeLens finished capturing the snapshot.",
    nextStep: "Retry to capture the latest branch state.",
  },
  "analysis.captureFailed": {
    summary:
      "ChangeLens could not capture a frozen Git snapshot for this comparison.",
    nextStep:
      "Check the repository state and retry, or return to Configure to pick another baseline.",
  },
  "analysis.readingModelTooLarge": {
    summary: "This change exceeded the analysis output size limit.",
    nextStep: "Return to Configure and compare against a closer baseline.",
  },
  "evidenceBinder.budgetExceeded": {
    summary: "The change evidence exceeded the configured analysis budget.",
    nextStep: "Return to Configure and compare against a closer baseline.",
  },
  "git.unavailable": {
    summary: "Git was not available while inspecting this repository.",
    nextStep: "Verify that Git is installed and available on PATH, then retry.",
  },
  "git.timedOut": {
    summary: "Git timed out while reading this repository.",
    nextStep: "Retry the analysis once repository activity settles.",
  },
  "analysis.unexpectedFailure": {
    summary: "The analysis engine stopped unexpectedly before finishing.",
    nextStep: "Retry the run, or return to Configure to check the comparison.",
  },
  "providerSettings.notConfigured": {
    summary: "No AI provider is configured.",
    nextStep: "Set up a provider in Setup before starting an analysis.",
  },
  "providerSettings.unreadable": {
    summary: "The saved provider settings cannot be read.",
    nextStep:
      "Replace or remove the saved settings in Setup, then start the analysis again.",
  },
  "providerSettings.storageFailed": {
    summary: "Provider settings could not be read.",
    nextStep:
      "Retry loading the provider settings in Setup, then start the analysis again.",
  },
  "providerSettings.staleRevision": {
    summary: "The saved provider settings changed before the analysis started.",
    nextStep:
      "Review the provider shown in Setup and start the analysis again.",
  },
};

export function describeAnalysisFailureCode(
  failureCode: string,
): AnalysisFailureCopy {
  return (
    failureCopyByCode[failureCode] ?? {
      summary: "The analysis engine could not complete this run.",
      nextStep:
        "Retry the run, or return to Configure to verify the comparison and provider settings.",
    }
  );
}
