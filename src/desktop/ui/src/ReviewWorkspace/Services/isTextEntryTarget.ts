/** Whether a key event target accepts typed text, so single-key shortcuts must leave it alone. */
export function isTextEntryTarget(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) return false;
  if (
    target instanceof HTMLTextAreaElement &&
    target.classList.contains("inputarea") &&
    target.closest(".monaco-editor") !== null &&
    target.closest(".find-widget") === null
  ) {
    return false;
  }
  return (
    target.isContentEditable ||
    target instanceof HTMLInputElement ||
    target instanceof HTMLTextAreaElement ||
    target instanceof HTMLSelectElement
  );
}
