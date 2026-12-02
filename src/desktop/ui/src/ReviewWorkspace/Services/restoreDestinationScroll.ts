import {
  destinationDrawerSelector,
  destinationPanelSelector,
} from "../Constants/destinationScrollConstants";
import type { DestinationScroll } from "../Models/DestinationScroll";

/** Puts the destination rendered inside the content column back at saved scroll offsets. */
export function restoreDestinationScroll(
  content: HTMLElement,
  scroll: DestinationScroll,
): void {
  const panel = content.querySelector(destinationPanelSelector);
  if (panel !== null) panel.scrollTop = scroll.panel;
  const drawer = content.querySelector(destinationDrawerSelector);
  if (drawer !== null) drawer.scrollTop = scroll.drawer;
}

/** Puts the explanation drawer rendered inside the content column back at a saved scroll offset. */
export function restoreDestinationDrawerScroll(
  content: HTMLElement,
  scrollTop: number,
): void {
  const drawer = content.querySelector(destinationDrawerSelector);
  if (drawer !== null) drawer.scrollTop = scrollTop;
}
