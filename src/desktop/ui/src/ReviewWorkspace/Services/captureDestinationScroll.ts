import {
  destinationDrawerSelector,
  destinationPanelSelector,
} from "../Constants/destinationScrollConstants";
import type { DestinationScroll } from "../Models/DestinationScroll";

/** Reads the scroll offsets of the destination rendered inside the content column. */
export function captureDestinationScroll(
  content: HTMLElement,
  previous?: DestinationScroll,
): DestinationScroll {
  const panel = content.querySelector(destinationPanelSelector);
  const drawer = content.querySelector(destinationDrawerSelector);
  return {
    panel: panel !== null ? panel.scrollTop : (previous?.panel ?? 0),
    drawer: drawer !== null ? drawer.scrollTop : (previous?.drawer ?? 0),
  };
}
