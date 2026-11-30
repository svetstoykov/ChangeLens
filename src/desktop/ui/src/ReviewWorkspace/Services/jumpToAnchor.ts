/** Scrolls to the element with the given id and moves keyboard focus to it. */
export function jumpToAnchor(anchorId: string): void {
  const target = document.getElementById(anchorId);
  if (target === null) return;
  target.scrollIntoView({ block: "start" });
  target.focus({ preventScroll: true });
}
