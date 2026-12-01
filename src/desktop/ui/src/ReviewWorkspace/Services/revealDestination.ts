import { reviewDestinationHeadingId } from "../Constants/reviewNavigationConstants";
import { findingAnchorId } from "./findingAnchorId";

/**
 * Brings a newly opened destination into view: the finding when one is named
 * and rendered, otherwise the top of the content column. Moves keyboard focus
 * to the finding, the destination heading, or the content column.
 */
export function revealDestination(
  content: HTMLElement,
  findingId: string | null,
): void {
  const finding =
    findingId === null
      ? null
      : document.getElementById(findingAnchorId(findingId));
  if (finding !== null) {
    finding.scrollIntoView({ block: "start" });
    finding.focus({ preventScroll: true });
    return;
  }

  const scroller = findScrollContainer(content);
  const visibleTop = scroller?.getBoundingClientRect().top ?? 0;
  const visibleBottom =
    scroller?.getBoundingClientRect().bottom ?? window.innerHeight;
  const contentTop = content.getBoundingClientRect().top;
  if (contentTop < visibleTop || contentTop >= visibleBottom) {
    content.scrollIntoView({ block: "start" });
  }
  const heading = document.getElementById(reviewDestinationHeadingId);
  (heading ?? content).focus({ preventScroll: true });
}

function findScrollContainer(element: HTMLElement): HTMLElement | null {
  for (
    let current = element.parentElement;
    current !== null;
    current = current.parentElement
  ) {
    const { overflowY } = getComputedStyle(current);
    if (overflowY === "auto" || overflowY === "scroll") return current;
  }
  return null;
}
