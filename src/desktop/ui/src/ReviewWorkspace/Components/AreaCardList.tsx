import type { OverviewAreaCard } from "../Models/OverviewAreaCard";
import { AreaCard } from "./AreaCard";

export interface AreaCardListProps {
  readonly cards: readonly OverviewAreaCard[];
  readonly onOpenArea: (areaId: string) => void;
}

export function AreaCardList({ cards, onOpenArea }: AreaCardListProps) {
  if (cards.length === 0) return null;

  return (
    <ol className="area-card-list" aria-label="Areas of the change">
      {cards.map((card) => (
        <AreaCard key={card.id} card={card} onOpen={onOpenArea} />
      ))}
    </ol>
  );
}
