import {
  destinationDrawerSelector,
  destinationPanelSelector,
} from "../Constants/destinationScrollConstants";
import type { DestinationScroll } from "../Models/DestinationScroll";

/** Reads the scroll offsets of the destination rendered inside the content column. */
export function captureDestinationScroll(
  content: HTMLElement,
): DestinationScroll {
  return {
    panel: content.querySelector(destinationPanelSelector)?.scrollTop ?? 0,
    drawer: content.querySelector(destinationDrawerSelector)?.scrollTop ?? 0,
  };
}
