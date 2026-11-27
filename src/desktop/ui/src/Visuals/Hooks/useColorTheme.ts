import { useCallback, useEffect, useState } from "react";
import type { ActionError } from "../../Actions/Models/ActionError";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import { darkColorSchemeMediaQuery } from "../Constants/colorThemeConstants";
import type { ColorThemePreferenceClient } from "../Interfaces/ColorThemePreferenceClient";
import type { ColorTheme } from "../Models/ColorTheme";
import {
  applyColorTheme,
  getSystemColorTheme,
} from "../Services/colorThemePreference";

export interface ColorThemeController {
  readonly colorTheme: ColorTheme;
  readonly themeError: ActionError | null;
  readonly applyStoredTheme: (storedTheme: ColorTheme | null) => void;
  readonly toggleColorTheme: () => Promise<void>;
  readonly dismissThemeError: () => void;
}

export function useColorTheme(
  colorThemePreferenceClient: ColorThemePreferenceClient,
): ColorThemeController {
  const [explicitTheme, setExplicitTheme] = useState<ColorTheme | null>(null);
  const [colorTheme, setColorTheme] = useState<ColorTheme>(getSystemColorTheme);
  const [themeError, setThemeError] = useState<ActionError | null>(null);

  useEffect(() => {
    if (explicitTheme !== null) return;
    const media = window.matchMedia(darkColorSchemeMediaQuery);
    const handleChange = (event: MediaQueryListEvent) => {
      const next = event.matches ? "dark" : "light";
      setColorTheme(next);
      applyColorTheme(next);
    };
    media.addEventListener("change", handleChange);
    return () => media.removeEventListener("change", handleChange);
  }, [explicitTheme]);

  const applyStoredTheme = useCallback((storedTheme: ColorTheme | null) => {
    setExplicitTheme(storedTheme);
    const appliedTheme = storedTheme ?? getSystemColorTheme();
    setColorTheme(appliedTheme);
    applyColorTheme(appliedTheme);
  }, []);

  async function toggleColorTheme(): Promise<void> {
    const nextTheme = colorTheme === "light" ? "dark" : "light";
    try {
      await colorThemePreferenceClient.setColorTheme(nextTheme);
      setThemeError(null);
      setExplicitTheme(nextTheme);
      setColorTheme(nextTheme);
      applyColorTheme(nextTheme);
    } catch (reason: unknown) {
      setThemeError(normalizeActionError(reason));
    }
  }

  return {
    colorTheme,
    themeError,
    applyStoredTheme,
    toggleColorTheme,
    dismissThemeError: () => setThemeError(null),
  };
}
