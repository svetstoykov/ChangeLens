import { useCallback, useRef, useState } from "react";
import type { ProviderSettingsClient } from "../Interfaces/ProviderSettingsClient";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import type { ProviderSettingsViewState } from "../Models/ProviderSettingsViewState";
import { toProviderSettingsViewState } from "../Services/toProviderSettingsViewState";

export interface ProviderSettingsController {
  readonly state: ProviderSettingsViewState;
  reload: () => Promise<void>;
  applyProfile: (profile: ProviderProfileSummary) => void;
  applyRemoved: () => void;
  applyViewState: (state: ProviderSettingsViewState) => void;
}

/**
 * Keeps the saved provider summary in application state so Setup can show it
 * with or without a repository. The app reloads it once the engine is ready
 * and on every startup retry.
 */
export function useProviderSettings(
  client: ProviderSettingsClient,
): ProviderSettingsController {
  const [state, setState] = useState<ProviderSettingsViewState>({
    status: "loading",
  });
  const generationRef = useRef(0);

  const load = useCallback(
    async (showLoading: boolean): Promise<void> => {
      const generation = ++generationRef.current;
      if (showLoading) {
        setState({ status: "loading" });
      }
      try {
        const result = await client.getProviderSettings();
        if (generation !== generationRef.current) return;
        setState(toProviderSettingsViewState(result));
      } catch {
        if (generation !== generationRef.current) return;
        setState({ status: "storageFailed" });
      }
    },
    [client],
  );

  const reload = useCallback(() => load(true), [load]);

  const applyProfile = useCallback((profile: ProviderProfileSummary) => {
    generationRef.current += 1;
    setState({ status: "configured", profile });
  }, []);

  const applyRemoved = useCallback(() => {
    generationRef.current += 1;
    setState({ status: "absent" });
  }, []);

  const applyViewState = useCallback((next: ProviderSettingsViewState) => {
    generationRef.current += 1;
    setState(next);
  }, []);

  return { state, reload, applyProfile, applyRemoved, applyViewState };
}
