import { useCallback, useEffect, useRef, useState } from "react";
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
 * Loads the saved provider settings once and keeps the summary in application
 * state so Setup can show it with or without a repository.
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

  useEffect(() => {
    const generation = ++generationRef.current;
    let isCurrent = true;
    client
      .getProviderSettings()
      .then((result) => {
        if (isCurrent && generation === generationRef.current) {
          setState(toProviderSettingsViewState(result));
        }
      })
      .catch(() => {
        if (isCurrent && generation === generationRef.current) {
          setState({ status: "storageFailed" });
        }
      });
    return () => {
      isCurrent = false;
      generationRef.current += 1;
    };
  }, [client]);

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
