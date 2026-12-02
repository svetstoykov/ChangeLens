import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingParticipant } from "../../Analysis/Models/ReadingParticipant";
import type { ReadingStatement } from "../../Analysis/Models/ReadingStatement";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceChip } from "../Models/EvidenceChip";
import type { EvidenceQuote } from "../Models/EvidenceQuote";
import type { ExplanationEntry } from "../Models/ExplanationEntry";
import type { FlowChip } from "../Models/FlowChip";
import type { RailFile } from "../Models/RailFile";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import { describeClaimTrust } from "./describeClaimTrust";
import { listAreaEvidence } from "./listAreaEvidence";

interface AreaFlow {
  readonly chips: readonly FlowChip[];
  readonly entries: readonly ExplanationEntry[];
}

interface CitedQuoteGroup {
  readonly evidence: ReadingEvidence;
  readonly focus: ReadingFocusRange[];
  readonly claimIds: string[];
}

/** Projects a workspace destination into what it renders; `null` when the destination names an area the model does not have. */
export function projectDestination(
  destination: WorkspaceDestination,
  model: ReadingModel,
  overview: ReviewOverview,
  quoteIndex: ClaimQuoteIndex,
): DestinationContent | null {
  const checkerRan = !model.assurances.some(
    (assurance) =>
      assurance.kind === "checkerNotRun" || assurance.kind === "checkerFailed",
  );
  const evidenceByNodeId = new Map(
    model.evidence.map((item) => [item.nodeId, item] as const),
  );

  switch (destination.kind) {
    case "area": {
      const areaIndex = model.areas.findIndex(
        (area) => area.id === destination.areaId,
      );
      const area = model.areas[areaIndex];
      if (area === undefined) return null;
      const findings = overview.findingGroups.byAreaId.get(area.id) ?? [];
      const quotes = projectQuotes(
        model,
        areaClaimIds(area, findings),
        area,
        evidenceByNodeId,
      );
      const flow = projectAreaFlow(
        area,
        checkerRan,
        evidenceByNodeId,
        quoteIndex,
      );
      return {
        context: `Area ${areaIndex + 1} of ${model.areas.length}`,
        title: area.title,
        summary: area.summary?.text ?? null,
        chips: flow.chips,
        files: projectRailFiles(quotes),
        entries: flow.entries,
        findings,
        quotes,
        checkerRan,
      };
    }
    case "acrossTheChange": {
      const findings = overview.findingGroups.acrossTheChange;
      const quotes = projectQuotes(
        model,
        findingClaimIds(findings),
        null,
        evidenceByNodeId,
      );
      return {
        context: "Across the change",
        title: "Across the change",
        summary: "Findings that span the change rather than one area.",
        chips: [],
        files: projectRailFiles(quotes),
        entries: [],
        findings,
        quotes,
        checkerRan,
      };
    }
    case "unexplainedFiles": {
      const groups = overview.coverage.unexplained ?? [];
      const files: readonly RailFile[] = groups.flatMap((group) =>
        group.files.map((file) => ({
          key: file.key,
          path: file.path,
          changed: true,
          note:
            file.detail === null
              ? group.label
              : `${group.label}: ${file.detail}`,
        })),
      );
      return {
        context: "Unexplained files",
        title: "Unexplained files",
        summary: "Changed files that no area cites.",
        chips: [],
        files,
        entries: [],
        findings: [],
        quotes: [],
        checkerRan,
      };
    }
  }
}

function projectQuotes(
  model: ReadingModel,
  claimIds: ReadonlySet<string>,
  area: ReadingArea | null,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): readonly EvidenceQuote[] {
  const groups = new Map<string, CitedQuoteGroup>();
  for (const citation of model.citations) {
    if (!claimIds.has(citation.claimId)) continue;
    const evidence = evidenceByNodeId.get(citation.nodeId);
    if (evidence === undefined) continue;
    const group = groups.get(citation.nodeId);
    if (group === undefined) {
      groups.set(citation.nodeId, {
        evidence,
        focus: [...citation.focus],
        claimIds: [citation.claimId],
      });
      continue;
    }
    group.focus.push(...citation.focus);
    if (!group.claimIds.includes(citation.claimId)) {
      group.claimIds.push(citation.claimId);
    }
  }

  const cited: readonly EvidenceQuote[] = [...groups.entries()].map(
    ([nodeId, group]) => ({
      key: nodeId,
      evidence: group.evidence,
      focus: group.focus,
      claimIds: group.claimIds,
    }),
  );
  if (area === null) return cited;

  const claimIdsByNodeId = areaClaimIdsByNodeId(area);
  const withNodeClaims = (
    nodeId: string,
    claimIds: readonly string[],
  ): readonly string[] => [
    ...claimIds,
    ...(claimIdsByNodeId.get(nodeId) ?? []).filter(
      (claimId) => !claimIds.includes(claimId),
    ),
  ];
  const quotedNodeIds = new Set(cited.map((quote) => quote.key));
  const extras = listAreaEvidence(area, evidenceByNodeId).flatMap((evidence) =>
    quotedNodeIds.has(evidence.nodeId)
      ? []
      : [
          {
            key: evidence.nodeId,
            evidence,
            focus: [],
            claimIds: withNodeClaims(evidence.nodeId, []),
          },
        ],
  );
  return [
    ...cited.map((quote) => ({
      ...quote,
      claimIds: withNodeClaims(quote.key, quote.claimIds),
    })),
    ...extras,
  ];
}

function areaClaimIdsByNodeId(
  area: ReadingArea,
): ReadonlyMap<string, readonly string[]> {
  const claims: readonly {
    readonly claimId: string;
    readonly evidenceNodeIds: readonly string[];
  }[] = [
    ...(area.summary === null ? [] : [area.summary]),
    ...area.orderedSteps,
    ...area.purposes,
    ...area.relationships,
  ];
  const claimIdsByNodeId = new Map<string, string[]>();
  for (const claim of claims) {
    for (const nodeId of claim.evidenceNodeIds) {
      const claimIds = claimIdsByNodeId.get(nodeId) ?? [];
      if (!claimIds.includes(claim.claimId)) claimIds.push(claim.claimId);
      claimIdsByNodeId.set(nodeId, claimIds);
    }
  }
  return claimIdsByNodeId;
}

function projectRailFiles(
  quotes: readonly EvidenceQuote[],
): readonly RailFile[] {
  const filesByPath = new Map<string, RailFile>();
  for (const quote of quotes) {
    const path = quote.evidence.path;
    if (filesByPath.has(path)) continue;
    filesByPath.set(path, {
      key: path,
      path,
      changed: quote.evidence.isChangedFile,
      note: null,
    });
  }
  const files = [...filesByPath.values()];
  return [
    ...files.filter((file) => file.changed),
    ...files.filter((file) => !file.changed),
  ];
}

function areaClaimIds(
  area: ReadingArea,
  findings: readonly ReadingFinding[],
): ReadonlySet<string> {
  const claimIds = new Set<string>();
  if (area.summary !== null) claimIds.add(area.summary.claimId);
  for (const step of area.orderedSteps) claimIds.add(step.claimId);
  for (const purpose of area.purposes) claimIds.add(purpose.claimId);
  for (const relationship of area.relationships) {
    claimIds.add(relationship.claimId);
  }
  for (const finding of findings) {
    claimIds.add(`${findingClaimIdPrefix}${finding.id}`);
  }
  return claimIds;
}

function findingClaimIds(
  findings: readonly ReadingFinding[],
): ReadonlySet<string> {
  return new Set(
    findings.map((finding) => `${findingClaimIdPrefix}${finding.id}`),
  );
}

function projectAreaFlow(
  area: ReadingArea,
  checkerRan: boolean,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
  quoteIndex: ClaimQuoteIndex,
): AreaFlow {
  switch (area.shape) {
    case "walk":
      return projectStatements(area.orderedSteps, checkerRan, quoteIndex);
    case "purposeCards":
      return projectStatements(area.purposes, checkerRan, quoteIndex);
    case "participantMap":
      return projectRelationships(area, checkerRan, quoteIndex);
    case "participantList":
      return projectParticipants(area.participants, evidenceByNodeId);
  }
}

function projectStatements(
  statements: readonly ReadingStatement[],
  checkerRan: boolean,
  quoteIndex: ClaimQuoteIndex,
): AreaFlow {
  return {
    chips: statements.map((statement) => ({
      key: statement.claimId,
      label: statement.text,
      endpoints: null,
      focus: { kind: "claim", claimId: statement.claimId },
    })),
    entries: statements.map((statement, index) => ({
      key: statement.claimId,
      number: index + 1,
      text: statement.text,
      detail: null,
      trustLabel: describeClaimTrust(statement.trust, checkerRan),
      focus: { kind: "claim", claimId: statement.claimId },
      chips: claimChips(statement.claimId, quoteIndex),
    })),
  };
}

function projectRelationships(
  area: ReadingArea,
  checkerRan: boolean,
  quoteIndex: ClaimQuoteIndex,
): AreaFlow {
  const names = new Map(
    area.participants.map(
      (participant) => [participant.id, participant.name] as const,
    ),
  );
  const nameOf = (participantId: string): string =>
    names.get(participantId) ?? participantId;
  const rows = area.relationships.map((relationship) => ({
    relationship,
    fromName: nameOf(relationship.fromParticipantId),
    toName: nameOf(relationship.toParticipantId),
  }));
  return {
    chips: rows.map(({ relationship, fromName, toName }) => ({
      key: relationship.claimId,
      label: relationship.kind,
      endpoints: `${fromName} → ${toName}`,
      focus: { kind: "claim", claimId: relationship.claimId },
    })),
    entries: rows.map(({ relationship, fromName, toName }, index) => ({
      key: relationship.claimId,
      number: index + 1,
      text: relationship.explanation,
      detail: `${fromName} ${relationship.kind} ${toName}`,
      trustLabel: describeClaimTrust(relationship.trust, checkerRan),
      focus: { kind: "claim", claimId: relationship.claimId },
      chips: claimChips(relationship.claimId, quoteIndex),
    })),
  };
}

function projectParticipants(
  participants: readonly ReadingParticipant[],
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): AreaFlow {
  return {
    chips: participants.map((participant) => ({
      key: participant.id,
      label: participant.name,
      endpoints: null,
      focus: {
        kind: "nodes",
        label: participant.name,
        nodeIds: participant.evidenceNodeIds,
      },
    })),
    entries: participants.map((participant, index) => ({
      key: participant.id,
      number: index + 1,
      text: participant.name,
      detail: participant.changed
        ? `${participant.role} · changed`
        : participant.role,
      trustLabel: null,
      focus: {
        kind: "nodes",
        label: participant.name,
        nodeIds: participant.evidenceNodeIds,
      },
      chips: nodeChips(participant.evidenceNodeIds, evidenceByNodeId),
    })),
  };
}

function claimChips(
  claimId: string,
  quoteIndex: ClaimQuoteIndex,
): readonly EvidenceChip[] {
  return (quoteIndex.get(claimId) ?? []).map((quote) => ({
    key: quote.key,
    label: `${basename(quote.evidence.path)}:${quote.citation.startLine}`,
    title: `${quote.evidence.path}, lines ${quote.citation.startLine}–${quote.citation.endLine}`,
  }));
}

function nodeChips(
  nodeIds: readonly string[],
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): readonly EvidenceChip[] {
  return nodeIds.flatMap((nodeId) => {
    const evidence = evidenceByNodeId.get(nodeId);
    if (evidence === undefined) return [];
    return [
      {
        key: nodeId,
        label: `${basename(evidence.path)}:${evidence.startLine}`,
        title: `${evidence.path}, lines ${evidence.startLine}–${evidence.endLine}`,
      },
    ];
  });
}

function basename(path: string): string {
  return path.slice(path.lastIndexOf("/") + 1);
}
