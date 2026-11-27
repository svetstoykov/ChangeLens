import { invokeAction } from "../../Actions/Services/invokeAction";
import type { ColorThemePreferenceClient } from "../Interfaces/ColorThemePreferenceClient";
import type { ColorTheme } from "../Models/ColorTheme";

interface ColorThemePreferenceResult {
  readonly colorTheme: ColorTheme | null;
}

export class TauriColorThemePreferenceClient implements ColorThemePreferenceClient {
  async getColorTheme(): Promise<ColorTheme | null> {
    const result = await invokeAction<ColorThemePreferenceResult>(
      "preference_get_color_theme",
    );
    return result.colorTheme;
  }

  async setColorTheme(colorTheme: ColorTheme): Promise<void> {
    await invokeAction<void>("preference_set_color_theme", { colorTheme });
  }
}
