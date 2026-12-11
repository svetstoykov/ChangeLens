import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingFinding } from "../../Analysis/Models/ReadingFinding";
import type { ReadingFocusRange } from "../../Analysis/Models/ReadingFocusRange";
import type { ReadingLimitationKind } from "../../Analysis/Models/ReadingLimitationKind";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingOmissionSourceKind } from "../../Analysis/Models/ReadingOmissionSourceKind";
import type { ReadingParticipant } from "../../Analysis/Models/ReadingParticipant";
import type { ReadingStatement } from "../../Analysis/Models/ReadingStatement";
import { findingClaimIdPrefix } from "../Constants/findingConstants";
import { limitationReasonSeparator } from "../Constants/readingLimitationConstants";
import type { ClaimQuoteIndex } from "../Models/ClaimQuoteIndex";
import type { CitationSymbolIndex } from "../Models/CitationSymbolIndex";
import type { CitationSymbolSummary } from "../Models/CitationSymbolSummary";
import type { DestinationContent } from "../Models/DestinationContent";
import type { EvidenceChip } from "../Models/EvidenceChip";
import type { EvidenceQuote } from "../Models/EvidenceQuote";
import type { ExplanationEntry } from "../Models/ExplanationEntry";
import type { FlowChip } from "../Models/FlowChip";
import type { RailFile } from "../Models/RailFile";
import type { ReviewOverview } from "../Models/ReviewOverview";
import type { UnexplainedOmission } from "../Models/UnexplainedOmission";
import type { WorkspaceDestination } from "../Models/WorkspaceDestination";
import {
  buildCitationSymbolIndex,
  symbolForCitation,
  symbolLabelForClaim,
  symbolLabelForNodes,
} from "./buildCitationSymbolIndex";
import { describeClaimTrust } from "./describeClaimTrust";
import { describeLimitationReason } from "./describeLimitationReason";
import { listAreaEvidence } from "./listAreaEvidence";
import { listUnexplainedRelatedTests } from "./projectStructuralSummary";
import { resolveCanonicalFile } from "./resolveCanonicalFile";
import { sanitizeReadingProse } from "./sanitizeReadingProse";

interface AreaFlow {
  readonly chips: readonly FlowChip[];
  readonly entries: readonly ExplanationEntry[];
}

interface CitedQuoteGroup {
  readonly evidence: ReadingEvidence;
  readonly focus: ReadingFocusRange[];
  readonly focusByClaimId: Map<string, ReadingFocusRange[]>;
  readonly claimIds: string[];
}

/** Projects a workspace destination into what it renders; `null` when the destination names an area the model does not have. */
export function projectDestination(
  destination: WorkspaceDestination,
  model: ReadingModel,
  overview: ReviewOverview,
  quoteIndex: ClaimQuoteIndex,
  changedFiles: readonly AnalysisChangedFile[] | null = null,
): DestinationContent | null {
  const checkerRan = !model.assurances.some(
    (assurance) =>
      assurance.kind === "checkerNotRun" || assurance.kind === "checkerFailed",
  );
  const evidenceByNodeId = new Map(
    model.evidence.map((item) => [item.nodeId, item] as const),
  );
  const symbolIndex = buildCitationSymbolIndex(model);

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
        symbolIndex,
      );
      const flow = projectAreaFlow(
        area,
        checkerRan,
        evidenceByNodeId,
        quoteIndex,
        symbolIndex,
      );
      return {
        context: `Area ${areaIndex + 1} of ${model.areas.length}`,
        title: area.title,
        summary: null,
        chips: flow.chips,
        files: projectRailFiles(quotes, changedFiles),
        entries: flow.entries,
        findings,
        omissions: [],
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
        symbolIndex,
      );
      return {
        context: "Across the change",
        title: "Across the change",
        summary: "Findings that span the change rather than one area.",
        chips: [],
        files: projectRailFiles(quotes, changedFiles),
        entries: [],
        findings,
        omissions: [],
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
          previousPath: file.previousPath,
          status: file.status,
          changed: true,
          withheld: group.key === "withheld",
          unexplained: true,
          note: file.details[0] ?? group.label,
          details: file.details,
        })),
      );

      const unexplainedFiles = groups.flatMap((g) => g.files);
      const knownPaths = new Set(files.map((file) => file.path));
      const unexplainedTestFiles: readonly RailFile[] =
        listUnexplainedRelatedTests(model.structural).flatMap((test) => {
          if (knownPaths.has(test.path)) return [];
          const changed = changedFiles?.find((file) => file.path === test.path);
          return [
            {
              key: `test:${test.path}`,
              path: test.path,
              previousPath: changed?.previousPath ?? null,
              status: changed?.status ?? "unchanged",
              changed: changed !== undefined,
              withheld: changed?.withheld ?? false,
              unexplained: true,
              note: "Linked test file that no area owns",
              details: [],
            },
          ];
        });

      const limitationKindBySourceKind: Record<
        ReadingOmissionSourceKind,
        ReadingLimitationKind
      > = {
        fileNotRead: "fileNotRead",
        noEvidenceSelected: "fileNotQuoted",
        policyExcluded: "fileNotQuoted",
      };

      const sourceKindLabels: Record<ReadingOmissionSourceKind, string> = {
        fileNotRead: "Not read by analysis",
        noEvidenceSelected: "Not quoted",
        policyExcluded: "Excluded by policy",
      };

      const omissions: readonly UnexplainedOmission[] =
        model.omissionSummaries.map((summary, index) => {
          const targetKind = limitationKindBySourceKind[summary.sourceKind];
          const sampledPaths = unexplainedFiles
            .filter((file) =>
              model.limitations.some(
                (limitation) =>
                  limitation.kind === targetKind &&
                  limitation.path !== null &&
                  (limitation.path === file.path ||
                    (file.previousPath !== null &&
                      limitation.path === file.previousPath)) &&
                  limitation.detail
                    .split(limitationReasonSeparator)
                    .includes(summary.reason),
              ),
            )
            .map((file) => file.path);

          return {
            key: `${summary.sourceKind}:${summary.reason}:${index}`,
            sourceKind: summary.sourceKind,
            label: sourceKindLabels[summary.sourceKind],
            reason: describeLimitationReason(summary.reason),
            totalCount: summary.totalCount,
            resolvedSampleCount: summary.resolvedSampleCount,
            hasUnsampledFiles: summary.totalCount > summary.resolvedSampleCount,
            sampledPaths,
          };
        });

      return {
        context: "Unexplained files",
        title: "Unexplained files",
        summary: "Changed files and linked tests that no area owns.",
        chips: [],
        files: [...files, ...unexplainedTestFiles],
        entries: [],
        findings: [],
        omissions,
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
  symbolIndex: CitationSymbolIndex,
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
        focusByClaimId: new Map([[citation.claimId, [...citation.focus]]]),
        claimIds: [citation.claimId],
      });
      continue;
    }
    group.focus.push(...citation.focus);
    const byClaim = group.focusByClaimId.get(citation.claimId);
    if (byClaim === undefined) {
      group.focusByClaimId.set(citation.claimId, [...citation.focus]);
    } else {
      byClaim.push(...citation.focus);
    }
    if (!group.claimIds.includes(citation.claimId)) {
      group.claimIds.push(citation.claimId);
    }
  }

  const cited: readonly EvidenceQuote[] = [...groups.entries()].map(
    ([nodeId, group]) => ({
      key: nodeId,
      evidence: group.evidence,
      focus: group.focus,
      focusByClaimId: group.focusByClaimId,
      claimIds: group.claimIds,
      symbols: symbolsOfNodes(symbolIndex, nodeId, group.claimIds),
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
            focusByClaimId: new Map(),
            claimIds: withNodeClaims(evidence.nodeId, []),
            symbols: symbolsOfNodes(
              symbolIndex,
              evidence.nodeId,
              withNodeClaims(evidence.nodeId, []),
            ),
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

function symbolsOfNodes(
  symbolIndex: CitationSymbolIndex,
  nodeId: string,
  claimIds: readonly string[],
): readonly CitationSymbolSummary[] {
  const symbols: CitationSymbolSummary[] = [];
  const seen = new Set<string>();
  for (const claimId of claimIds) {
    const symbol = symbolForCitation(symbolIndex, claimId, nodeId);
    if (symbol === null || seen.has(symbol.label)) continue;
    seen.add(symbol.label);
    symbols.push(symbol);
  }
  return symbols;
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
  changedFiles: readonly AnalysisChangedFile[] | null,
): readonly RailFile[] {
  const filesByPath = new Map<string, RailFile>();
  for (const quote of quotes) {
    const resolved =
      changedFiles !== null
        ? resolveCanonicalFile(
            quote.evidence.path,
            quote.evidence.side,
            changedFiles,
          )
        : null;

    const canonicalPath = resolved?.path ?? quote.evidence.path;

    if (filesByPath.has(canonicalPath)) continue;

    if (resolved !== null) {
      filesByPath.set(canonicalPath, {
        key: canonicalPath,
        path: canonicalPath,
        previousPath: resolved.previousPath,
        status: resolved.status,
        changed: true,
        withheld: resolved.withheld,
        unexplained: false,
        note: null,
        details: [],
      });
    } else {
      filesByPath.set(canonicalPath, {
        key: canonicalPath,
        path: canonicalPath,
        previousPath: null,
        status: "unchanged",
        changed: false,
        withheld: false,
        unexplained: false,
        note: null,
        details: [],
      });
    }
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
  symbolIndex: CitationSymbolIndex,
): AreaFlow {
  const shapeFlow = projectShapeFlow(
    area,
    checkerRan,
    evidenceByNodeId,
    quoteIndex,
    symbolIndex,
  );
  const { chips } = shapeFlow;

  if (area.summary === null) return shapeFlow;

  const startNumber = 2;
  const summaryEntry: ExplanationEntry = {
    key: area.summary.claimId,
    number: 1,
    text: sanitizeReadingProse(area.summary.text),
    detail: "Area summary",
    trustLabel: describeClaimTrust(area.summary.trust, checkerRan),
    focus: { kind: "claim", claimId: area.summary.claimId },
    chips: claimChips(area.summary.claimId, quoteIndex),
  };
  const entries: readonly ExplanationEntry[] = [
    summaryEntry,
    ...shapeFlow.entries.map((entry, index) => ({
      ...entry,
      number: startNumber + index,
    })),
  ];
  return { chips, entries };
}

function projectShapeFlow(
  area: ReadingArea,
  checkerRan: boolean,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
  quoteIndex: ClaimQuoteIndex,
  symbolIndex: CitationSymbolIndex,
): AreaFlow {
  switch (area.shape) {
    case "walk":
      return projectStatements(
        area.orderedSteps,
        checkerRan,
        quoteIndex,
        symbolIndex,
      );
    case "purposeCards":
      return projectStatements(
        area.purposes,
        checkerRan,
        quoteIndex,
        symbolIndex,
      );
    case "participantMap":
      return projectRelationships(area, checkerRan, quoteIndex, symbolIndex);
    case "participantList":
      return projectParticipants(
        area.participants,
        evidenceByNodeId,
        symbolIndex,
      );
  }
}

function projectStatements(
  statements: readonly ReadingStatement[],
  checkerRan: boolean,
  quoteIndex: ClaimQuoteIndex,
  symbolIndex: CitationSymbolIndex,
): AreaFlow {
  return {
    chips: statements.map((statement) => ({
      key: statement.claimId,
      label: sanitizeReadingProse(statement.text),
      endpoints: null,
      symbolLabel: symbolLabelForClaim(symbolIndex, statement.claimId),
      focus: { kind: "claim", claimId: statement.claimId },
    })),
    entries: statements.map((statement, index) => ({
      key: statement.claimId,
      number: index + 1,
      text: sanitizeReadingProse(statement.text),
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
  symbolIndex: CitationSymbolIndex,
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
    chips: rows.map(({ relationship, fromName, toName }) => {
      const symbolLabel = symbolLabelForClaim(
        symbolIndex,
        relationship.claimId,
      );
      return {
        key: relationship.claimId,
        label: relationship.kind,
        endpoints: { from: fromName, to: toName },
        symbolLabel:
          symbolLabel === fromName || symbolLabel === toName
            ? null
            : symbolLabel,
        focus: { kind: "claim", claimId: relationship.claimId },
      };
    }),
    entries: rows.map(({ relationship, fromName, toName }, index) => ({
      key: relationship.claimId,
      number: index + 1,
      text: sanitizeReadingProse(relationship.explanation),
      detail: `${fromName} ${relationship.kind.replace(/-/g, " ")} ${toName}`,
      trustLabel: describeClaimTrust(relationship.trust, checkerRan),
      focus: { kind: "claim", claimId: relationship.claimId },
      chips: claimChips(relationship.claimId, quoteIndex),
    })),
  };
}

function projectParticipants(
  participants: readonly ReadingParticipant[],
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
  symbolIndex: CitationSymbolIndex,
): AreaFlow {
  return {
    chips: participants.map((participant) => ({
      key: participant.id,
      label: participant.name,
      endpoints: null,
      symbolLabel: symbolLabelForNodes(
        symbolIndex,
        participant.evidenceNodeIds,
      ),
      focus: {
        kind: "nodes",
        key: participant.id,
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
        key: participant.id,
        label: participant.name,
        nodeIds: participant.evidenceNodeIds,
      },
      chips: nodeChips(participant, evidenceByNodeId),
    })),
  };
}

function claimChips(
  claimId: string,
  quoteIndex: ClaimQuoteIndex,
): readonly EvidenceChip[] {
  return (quoteIndex.get(claimId) ?? []).map((quote) => ({
    key: quote.key,
    fileName: basename(quote.evidence.path),
    line: quote.citation.startLine,
    title: `${quote.evidence.path}, lines ${quote.citation.startLine}–${quote.citation.endLine}`,
    focus: {
      kind: "claim",
      claimId,
      nodeId: quote.citation.nodeId,
    },
  }));
}

function nodeChips(
  participant: ReadingParticipant,
  evidenceByNodeId: ReadonlyMap<string, ReadingEvidence>,
): readonly EvidenceChip[] {
  return participant.evidenceNodeIds.flatMap((nodeId) => {
    const evidence = evidenceByNodeId.get(nodeId);
    if (evidence === undefined) return [];
    return [
      {
        key: nodeId,
        fileName: basename(evidence.path),
        line: evidence.startLine,
        title: `${evidence.path}, lines ${evidence.startLine}–${evidence.endLine}`,
        focus: {
          kind: "nodes",
          key: `${participant.id}:${nodeId}`,
          label: `${participant.name} (${basename(evidence.path)}:${evidence.startLine})`,
          nodeIds: [nodeId],
        },
      },
    ];
  });
}

function basename(path: string): string {
  return path.slice(path.lastIndexOf("/") + 1);
}
