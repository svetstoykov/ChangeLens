import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";

/** Returns the distinct evidence nodes referenced by an area's summary, steps, purposes, relationships, and participants. */
export function listAreaEvidence(
  area: ReadingArea,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): readonly ReadingEvidence[] {
  const nodeIds = new Set<string>([
    ...(area.summary?.evidenceNodeIds ?? []),
    ...area.orderedSteps.flatMap((step) => step.evidenceNodeIds),
    ...area.purposes.flatMap((purpose) => purpose.evidenceNodeIds),
    ...area.relationships.flatMap(
      (relationship) => relationship.evidenceNodeIds,
    ),
    ...area.participants.flatMap((participant) => participant.evidenceNodeIds),
  ]);
  return [...nodeIds].flatMap((nodeId) => {
    const evidence = evidenceByNodeId.get(nodeId);
    return evidence === undefined ? [] : [evidence];
  });
}
