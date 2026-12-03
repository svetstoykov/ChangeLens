/** Monaco theme names defined by `setupMonacoThemes` from the ChangeLens color tokens. */
export const monacoLightThemeName = "changelens-light";

export const monacoDarkThemeName = "changelens-dark";

/** Diff-editor container width in pixels at or below which Monaco switches a side-by-side diff to inline. */
export const monacoSideBySideBreakpointPx = 900;

/** Unchanged lines kept visible around each changed hunk when key changes are shown. */
export const monacoUnchangedContextLines = 3;

/** Smallest unchanged gap that Monaco folds away when key changes are shown. */
export const monacoUnchangedMinimumLines = 3;

/** Unchanged lines revealed when a folded region is expanded. */
export const monacoUnchangedRevealLines = 20;

/** URI scheme for `ITextModel`s cached by the Monaco model store. */
export const monacoUriScheme = "changelens";

/** Highest claim number that gets a circled digit glyph; higher numbers render a dot. */
export const maxCircledMarkerNumber = 20;
