import type { KeyedItem } from "../Models/KeyedItem";

/** Pairs each item with a key that stays unique when several items share the same base key. */
export function keyByOccurrence<T>(
  items: readonly T[],
  baseKey: (item: T) => string,
): readonly KeyedItem<T>[] {
  const seen = new Map<string, number>();
  return items.map((value) => {
    const base = baseKey(value);
    const occurrence = (seen.get(base) ?? 0) + 1;
    seen.set(base, occurrence);
    return { key: `${base}#${occurrence}`, value };
  });
}
