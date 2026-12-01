/** Scrolls the rail itself, never the page, so its current entry is inside the rail's visible area. */
export function keepCurrentRailItemVisible(rail: HTMLElement): void {
  const current = rail.querySelector<HTMLElement>('[aria-current="true"]');
  if (current === null) return;
  const railBox = rail.getBoundingClientRect();
  const itemBox = current.getBoundingClientRect();
  if (itemBox.top < railBox.top) {
    rail.scrollTop -= railBox.top - itemBox.top;
  } else if (itemBox.bottom > railBox.bottom) {
    rail.scrollTop += itemBox.bottom - railBox.bottom;
  }
}
