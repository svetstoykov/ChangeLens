import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import { AreaCard } from "./AreaCard";

export interface AreaCardListProps {
  readonly cards: readonly OverviewAreaCard[];
}

export function AreaCardList({ cards }: AreaCardListProps) {
  if (cards.length === 0) return null;

  return (
    <ol className="area-card-list" aria-label="Areas of the change">
      {cards.map((card) => (
        <AreaCard key={card.id} card={card} />
      ))}
    </ol>
  );
}
