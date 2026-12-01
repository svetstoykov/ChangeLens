import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import { ReadingClaimQuotes } from "./ReadingClaimQuotes";
import { ReadingParticipantList } from "./ReadingParticipantList";

export interface ReadingAreaSectionProps {
  readonly area: ReadingArea;
  readonly quoteIndex: ClaimQuoteIndex;
}

export function ReadingAreaSection({
  area,
  quoteIndex,
}: ReadingAreaSectionProps) {
  const participantsById = new Map(
    area.participants.map(
      (participant) => [participant.id, participant] as const,
    ),
  );
  const nameFor = (participantId: string): string =>
    participantsById.get(participantId)?.name ?? participantId;

  return (
    <div className="reading-area">
      <ReadingParticipantList participants={area.participants} />
      {area.shape === "walk" && area.orderedSteps.length > 0 ? (
        <ol className="reading-steps">
          {area.orderedSteps.map((step, index) => (
            <li key={step.claimId} className="reading-step">
              <span className="reading-step-number" aria-hidden="true">
                {index + 1}
              </span>
              <div className="reading-step-body">
                <p className="reading-statement-text">{step.text}</p>
                <ReadingClaimQuotes
                  claimId={step.claimId}
                  quoteIndex={quoteIndex}
                />
              </div>
            </li>
          ))}
        </ol>
      ) : null}
      {area.shape === "purposeCards" && area.purposes.length > 0 ? (
        <ul className="reading-purposes">
          {area.purposes.map((purpose) => (
            <li key={purpose.claimId} className="reading-purpose">
              <p className="reading-statement-text">{purpose.text}</p>
              <ReadingClaimQuotes
                claimId={purpose.claimId}
                quoteIndex={quoteIndex}
              />
            </li>
          ))}
        </ul>
      ) : null}
      {area.shape === "participantMap" && area.relationships.length > 0 ? (
        <ul className="reading-relationships">
          {area.relationships.map((relationship) => (
            <li key={relationship.id} className="reading-relationship">
              <p className="reading-relationship-line">
                <span className="reading-relationship-endpoint">
                  {nameFor(relationship.fromParticipantId)}
                </span>
                <span className="reading-relationship-kind">
                  {relationship.kind}
                </span>
                <span className="reading-relationship-endpoint">
                  {nameFor(relationship.toParticipantId)}
                </span>
              </p>
              <p className="reading-relationship-explanation">
                {relationship.explanation}
              </p>
              <ReadingClaimQuotes
                claimId={relationship.claimId}
                quoteIndex={quoteIndex}
              />
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}
