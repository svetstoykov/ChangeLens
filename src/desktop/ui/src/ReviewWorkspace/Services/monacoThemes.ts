import type { editor } from "monaco-editor/editor.js";
import {
  monacoDarkThemeName,
  monacoLightThemeName,
} from "../Constants/monacoConstants";
import type { MonacoApi } from "../Models/MonacoRuntime";

type MonacoBaseTheme = "vs" | "vs-dark";

interface MonacoPalette {
  readonly base: MonacoBaseTheme;
  readonly surface: string;
  readonly surfaceHover: string;
  readonly border: string;
  readonly borderStrong: string;
  readonly text: string;
  readonly textTertiary: string;
  readonly accent: string;
  readonly accentStrong: string;
  readonly accentSoft: string;
  readonly accentBorder: string;
  readonly success: string;
  readonly successSoft: string;
  readonly inference: string;
  readonly dangerSoft: string;
}

const lightFallbackPalette: Omit<MonacoPalette, "base"> = {
  surface: "#ffffff",
  surfaceHover: "#e9eef2",
  border: "#c7d0d8",
  borderStrong: "#aeb9c3",
  text: "#182026",
  textTertiary: "#5e6a75",
  accent: "#2f63d7",
  accentStrong: "#244ab5",
  accentSoft: "#edf3ff",
  accentBorder: "#b5ccff",
  success: "#067365",
  successSoft: "#d7f3ec",
  inference: "#6d4cc5",
  dangerSoft: "#fff0ed",
};

const darkFallbackPalette: Omit<MonacoPalette, "base"> = {
  surface: "#16202b",
  surfaceHover: "#1b2940",
  border: "#263241",
  borderStrong: "#526076",
  text: "#e1e2ec",
  textTertiary: "#929daf",
  accent: "#4c81f5",
  accentStrong: "#8eafff",
  accentSoft: "#172747",
  accentBorder: "#36538c",
  success: "#40d7c2",
  successSoft: "#0b2623",
  inference: "#d0bcff",
  dangerSoft: "#3a1c23",
};

function toHexByte(value: number): string {
  const clamped = Math.min(255, Math.max(0, Math.round(value)));
  return clamped.toString(16).padStart(2, "0");
}

function parseColorChannel(part: string | undefined): number | null {
  if (part === undefined) {
    return null;
  }
  const percent = /^([\d.]+)%$/.exec(part);
  if (percent !== null) {
    const numberText = percent[1];
    if (numberText === undefined) {
      return null;
    }
    const value = Number(numberText);
    return Number.isFinite(value) ? (value / 100) * 255 : null;
  }
  const value = Number(part);
  return Number.isFinite(value) ? value : null;
}

function parseRgbColor(value: string): string | null {
  const match =
    /^rgba?\(\s*([\d.]+%?)\s*[,/ ]\s*([\d.]+%?)\s*[,/ ]\s*([\d.]+%?)(?:\s*[,/]\s*([\d.]+%?)\s*)?\)$/.exec(
      value,
    );
  if (match === null) {
    return null;
  }
  const red = parseColorChannel(match[1]);
  const green = parseColorChannel(match[2]);
  const blue = parseColorChannel(match[3]);
  if (red === null || green === null || blue === null) {
    return null;
  }
  const alpha =
    match[4] === undefined ? null : (parseColorChannel(match[4]) ?? null);
  if (alpha !== null && alpha < 255) {
    const alphaHex = toHexByte(alpha);
    return `#${toHexByte(red)}${toHexByte(green)}${toHexByte(blue)}${alphaHex}`;
  }
  return `#${toHexByte(red)}${toHexByte(green)}${toHexByte(blue)}`;
}

/** Normalizes a CSS color to the `#rrggbb` or `#rrggbbaa` form Monaco theme data requires, falling back when unparsable. */
function normalizeHexColor(value: string, fallback: string): string {
  const trimmed = value.trim().toLowerCase();
  if (/^#[0-9a-f]{3}$/.test(trimmed)) {
    const red = trimmed.slice(1, 2);
    const green = trimmed.slice(2, 3);
    const blue = trimmed.slice(3, 4);
    return `#${red}${red}${green}${green}${blue}${blue}`;
  }
  if (/^#[0-9a-f]{6}$/.test(trimmed) || /^#[0-9a-f]{8}$/.test(trimmed)) {
    return trimmed;
  }
  const rgb = parseRgbColor(trimmed);
  if (rgb !== null) {
    return rgb;
  }
  return fallback.toLowerCase();
}

function withAlpha(color: string, alphaHex: string): string {
  if (/^#[0-9a-f]{6}([0-9a-f]{2})?$/.test(color)) {
    return `#${color.slice(1, 7)}${alphaHex}`;
  }
  return color;
}

function readToken(name: string, fallback: string): string {
  const value = getComputedStyle(document.documentElement)
    .getPropertyValue(name)
    .trim();
  return normalizeHexColor(value, fallback);
}

function buildPalette(
  base: MonacoBaseTheme,
  fallbacks: Omit<MonacoPalette, "base">,
): MonacoPalette {
  return {
    base,
    surface: readToken("--surface", fallbacks.surface),
    surfaceHover: readToken("--surface-hover", fallbacks.surfaceHover),
    border: readToken("--border", fallbacks.border),
    borderStrong: readToken("--border-strong", fallbacks.borderStrong),
    text: readToken("--text", fallbacks.text),
    textTertiary: readToken("--text-tertiary", fallbacks.textTertiary),
    accent: readToken("--accent", fallbacks.accent),
    accentStrong: readToken("--accent-strong", fallbacks.accentStrong),
    accentSoft: readToken("--accent-soft", fallbacks.accentSoft),
    accentBorder: readToken("--accent-border", fallbacks.accentBorder),
    success: readToken("--success", fallbacks.success),
    successSoft: readToken("--success-soft", fallbacks.successSoft),
    inference: readToken("--inference", fallbacks.inference),
    dangerSoft: readToken("--danger-soft", fallbacks.dangerSoft),
  };
}

function tokenColor(hexColor: string): string {
  return hexColor.startsWith("#") ? hexColor.slice(1) : hexColor;
}

function buildThemeData(palette: MonacoPalette): editor.IStandaloneThemeData {
  return {
    base: palette.base,
    inherit: true,
    rules: [
      { token: "", foreground: tokenColor(palette.text) },
      {
        token: "comment",
        foreground: tokenColor(palette.textTertiary),
        fontStyle: "italic",
      },
      { token: "keyword", foreground: tokenColor(palette.accentStrong) },
      { token: "string", foreground: tokenColor(palette.success) },
      { token: "number", foreground: tokenColor(palette.inference) },
      { token: "type", foreground: tokenColor(palette.inference) },
    ],
    colors: {
      "editor.background": palette.surface,
      "editor.foreground": palette.text,
      "editorGutter.background": palette.surface,
      "editorLineNumber.foreground": palette.textTertiary,
      "editorLineNumber.activeForeground": palette.text,
      "editor.lineHighlightBackground": palette.surfaceHover,
      "editor.lineHighlightBorder": "#00000000",
      "editor.selectionBackground": palette.accentSoft,
      "editor.selectionHighlightBackground": withAlpha(
        palette.accentSoft,
        "80",
      ),
      "editorWidget.background": palette.surface,
      "editorWidget.border": palette.border,
      "editorHoverWidget.background": palette.surface,
      "editorHoverWidget.border": palette.border,
      "editorOverviewRuler.border": palette.border,
      "editorBracketMatch.background": palette.accentSoft,
      "editorBracketMatch.border": palette.accentBorder,
      "scrollbarSlider.background": withAlpha(palette.border, "80"),
      "scrollbarSlider.hoverBackground": withAlpha(palette.borderStrong, "b3"),
      "scrollbarSlider.activeBackground": withAlpha(palette.accent, "d9"),
      "diffEditor.border": palette.border,
      "diffEditor.diagonalFill": withAlpha(palette.border, "66"),
      "diffEditor.insertedTextBackground": withAlpha(palette.successSoft, "7a"),
      "diffEditor.insertedLineBackground": withAlpha(palette.successSoft, "66"),
      "diffEditor.removedTextBackground": withAlpha(palette.dangerSoft, "7a"),
      "diffEditor.removedLineBackground": withAlpha(palette.dangerSoft, "66"),
      "diffEditorGutter.insertedLineBackground": withAlpha(
        palette.successSoft,
        "8c",
      ),
      "diffEditorGutter.removedLineBackground": withAlpha(
        palette.dangerSoft,
        "8c",
      ),
    },
  };
}

function activeThemeName(): string {
  return document.documentElement.dataset.theme === "dark"
    ? monacoDarkThemeName
    : monacoLightThemeName;
}

/**
 * Defines the `changelens-light` and `changelens-dark` Monaco themes from the
 * computed ChangeLens color tokens, applies the theme matching the current
 * `data-theme`, keeps both in sync on `data-theme` changes, and returns a
 * function that re-defines and re-applies the themes on demand.
 */
export function setupMonacoThemes(monaco: MonacoApi): () => void {
  function syncThemes(): void {
    const isDark = document.documentElement.dataset.theme === "dark";
    monaco.editor.defineTheme(
      monacoLightThemeName,
      buildThemeData(
        isDark
          ? { base: "vs", ...lightFallbackPalette }
          : buildPalette("vs", lightFallbackPalette),
      ),
    );
    monaco.editor.defineTheme(
      monacoDarkThemeName,
      buildThemeData(
        isDark
          ? buildPalette("vs-dark", darkFallbackPalette)
          : { base: "vs-dark", ...darkFallbackPalette },
      ),
    );
    monaco.editor.setTheme(activeThemeName());
  }

  syncThemes();

  const observer = new MutationObserver(syncThemes);
  observer.observe(document.documentElement, {
    attributeFilter: ["data-theme"],
  });

  return syncThemes;
}
