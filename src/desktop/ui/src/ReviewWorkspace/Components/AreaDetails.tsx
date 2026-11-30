import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { FindingGroups } from "../Models/FindingGroups";
import { AcrossTheChangeSection } from "./AcrossTheChangeSection";
import { ReadingAreaSection } from "./ReadingAreaSection";

export interface AreaDetailsProps {
  readonly model: ReadingModel;
  readonly findingGroups: FindingGroups;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function AreaDetails({
  model,
  findingGroups,
  quoteIndex,
}: AreaDetailsProps) {
  return (
    <section className="area-details" aria-labelledby="area-details-heading">
      <h3 id="area-details-heading">Area details</h3>
      {model.areas.map((area) => (
        <ReadingAreaSection
          key={area.id}
          area={area}
          findings={findingGroups.byAreaId.get(area.id) ?? []}
          quoteIndex={quoteIndex}
        />
      ))}
      <AcrossTheChangeSection
        findings={findingGroups.acrossTheChange}
        quoteIndex={quoteIndex}
      />
    </section>
  );
}
