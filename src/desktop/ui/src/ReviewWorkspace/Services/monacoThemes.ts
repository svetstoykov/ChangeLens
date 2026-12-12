import type { editor } from "monaco-editor/editor.js";
import {
  monacoDarkThemeName,
  monacoLightThemeName,
} from "../Constants/monacoConstants";
import type { MonacoApi } from "../Models/MonacoRuntime";

type MonacoBaseTheme = "vs" | "vs-dark";

interface MonacoPalette {
  readonly base: MonacoBaseTheme;
  readonly codeBg: string;
  readonly surface: string;
  readonly hover: string;
  readonly border: string;
  readonly borderStrong: string;
  readonly text: string;
  readonly textTertiary: string;
  readonly accent: string;
  readonly accentStrong: string;
  readonly selection: string;
  readonly accentBorder: string;
  readonly success: string;
  readonly inference: string;
  readonly addLine: string;
  readonly addText: string;
  readonly addGutter: string;
  readonly delLine: string;
  readonly delText: string;
  readonly delGutter: string;
}

const lightFallbackPalette: Omit<MonacoPalette, "base"> = {
  codeBg: "#fafbfc",
  surface: "#ffffff",
  hover: "#f1f4f8",
  border: "#e2e6ec",
  borderStrong: "#cbd3de",
  text: "#111418",
  textTertiary: "#6b7280",
  accent: "#2f63eb",
  accentStrong: "#1e4fd4",
  selection: "#dbe6fd",
  accentBorder: "#2f63eb47",
  success: "#0d7a5f",
  inference: "#6d4aff",
  addLine: "#0d7a5f17",
  addText: "#0d7a5f26",
  addGutter: "#0d7a5f2e",
  delLine: "#c92a2a14",
  delText: "#c92a2a24",
  delGutter: "#c92a2a29",
};

const darkFallbackPalette: Omit<MonacoPalette, "base"> = {
  codeBg: "#0f1217",
  surface: "#15181f",
  hover: "#1b2029",
  border: "#242934",
  borderStrong: "#343b4a",
  text: "#eef0f4",
  textTertiary: "#7a8394",
  accent: "#5b86ff",
  accentStrong: "#84a6ff",
  selection: "#243661",
  accentBorder: "#5b86ff57",
  success: "#38c998",
  inference: "#b49bff",
  addLine: "#38c9981c",
  addText: "#38c9982e",
  addGutter: "#38c99838",
  delLine: "#f2726f1f",
  delText: "#f2726f33",
  delGutter: "#f2726f38",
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

function parseAlphaChannel(part: string | undefined): number | null {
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
  if (!Number.isFinite(value)) {
    return null;
  }
  return value <= 1 ? value * 255 : value;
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
    match[4] === undefined ? null : (parseAlphaChannel(match[4]) ?? null);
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
    codeBg: readToken("--editor-bg", fallbacks.codeBg),
    surface: readToken("--editor-surface", fallbacks.surface),
    hover: readToken("--editor-hover", fallbacks.hover),
    border: readToken("--editor-border", fallbacks.border),
    borderStrong: readToken("--editor-border-strong", fallbacks.borderStrong),
    text: readToken("--text", fallbacks.text),
    textTertiary: readToken("--text-tertiary", fallbacks.textTertiary),
    accent: readToken("--accent", fallbacks.accent),
    accentStrong: readToken("--accent-strong", fallbacks.accentStrong),
    selection: readToken("--editor-selection", fallbacks.selection),
    accentBorder: readToken("--accent-border", fallbacks.accentBorder),
    success: readToken("--success", fallbacks.success),
    inference: readToken("--inference", fallbacks.inference),
    addLine: readToken("--editor-add-line", fallbacks.addLine),
    addText: readToken("--editor-add-text", fallbacks.addText),
    addGutter: readToken("--editor-add-gutter", fallbacks.addGutter),
    delLine: readToken("--editor-del-line", fallbacks.delLine),
    delText: readToken("--editor-del-text", fallbacks.delText),
    delGutter: readToken("--editor-del-gutter", fallbacks.delGutter),
  };
}

function tokenColor(hexColor: string): string {
  return hexColor.startsWith("#") ? hexColor.slice(1, 7) : hexColor;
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
      "editor.background": palette.codeBg,
      "editor.foreground": palette.text,
      "editorGutter.background": palette.codeBg,
      "editorLineNumber.foreground": palette.textTertiary,
      "editorLineNumber.activeForeground": palette.text,
      "editor.lineHighlightBackground": palette.hover,
      "editor.lineHighlightBorder": "#00000000",
      "editor.selectionBackground": palette.selection,
      "editor.selectionHighlightBackground": withAlpha(palette.selection, "99"),
      "editorWidget.background": palette.surface,
      "editorWidget.border": palette.border,
      "editorHoverWidget.background": palette.surface,
      "editorHoverWidget.border": palette.border,
      "editorOverviewRuler.border": palette.border,
      "editorBracketMatch.background": palette.selection,
      "editorBracketMatch.border": palette.accentBorder,
      "scrollbarSlider.background": withAlpha(palette.borderStrong, "80"),
      "scrollbarSlider.hoverBackground": withAlpha(palette.borderStrong, "bf"),
      "scrollbarSlider.activeBackground": withAlpha(palette.accent, "cc"),
      "diffEditor.border": palette.border,
      "diffEditor.diagonalFill": withAlpha(palette.border, "66"),
      "diffEditor.insertedTextBackground": palette.addText,
      "diffEditor.insertedLineBackground": palette.addLine,
      "diffEditor.removedTextBackground": palette.delText,
      "diffEditor.removedLineBackground": palette.delLine,
      "diffEditorGutter.insertedLineBackground": palette.addGutter,
      "diffEditorGutter.removedLineBackground": palette.delGutter,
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
