import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { ReadingArea } from "../../Analysis/Models/ReadingArea";
import type { ReadingAssurance } from "../../Analysis/Models/ReadingAssurance";
import type { ReadingCitation } from "../../Analysis/Models/ReadingCitation";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingShape } from "../../Analysis/Models/ReadingShape";
import type { ReadingStatement } from "../../Analysis/Models/ReadingStatement";
import type { FakeScenario } from "../Models/FakeScenario";
import type { FakeScenarioSpec } from "../Models/FakeScenarioSpec";
import { classifyFakeChangedFileKind } from "./classifyFakeChangedFileKind";
import { emptyStructural } from "./fakeSampleData";

const areaShapes: readonly ReadingShape[] = [
  "walk",
  "participantMap",
  "purposeCards",
  "participantList",
];

const defaultAssurances: readonly ReadingAssurance[] = [
  {
    kind: "checkerNotRun",
    detail: "Claim checking was not run.",
    claimId: null,
  },
  {
    kind: "buildNotExecuted",
    detail: "The build was not executed by ChangeLens.",
    claimId: null,
  },
  {
    kind: "testsNotExecuted",
    detail: "Tests were not executed by ChangeLens.",
    claimId: null,
  },
];

/** The repository path of the changed file at `index` in a synthetic scenario. */
export function syntheticPath(index: number): string {
  return `src/Feature${(index % 5) + 1}/Component${index + 1}.cs`;
}

export function nodeIdOf(index: number): string {
  return `node-${index}`;
}

function statement(
  claimId: string,
  text: string,
  evidenceNodeIds: readonly string[],
): ReadingStatement {
  return { claimId, text, trust: "derived", evidenceNodeIds };
}

function changedFileAt(
  index: number,
  total: number,
  covered: number,
): AnalysisChangedFile {
  const status =
    index === total - 1 && index >= covered
      ? "deleted"
      : index % 5 === 2
        ? "added"
        : "modified";
  const path = syntheticPath(index);
  return {
    path,
    previousPath: null,
    status,
    withheld: false,
    kind: classifyFakeChangedFileKind(path),
  };
}

function evidenceAt(index: number): ReadingEvidence {
  return {
    nodeId: nodeIdOf(index),
    path: syntheticPath(index),
    side: "after",
    startLine: 10,
    endLine: 14,
    isChangedFile: true,
    isRedacted: false,
    isTruncated: false,
    text: [
      `public sealed class Component${index + 1}`,
      "{",
      "    public int Run(int input) => input + 1;",
      "}",
      "",
    ].join("\n"),
  };
}

function citationFor(claimId: string, nodeId: string): ReadingCitation {
  const index = Number(nodeId.slice("node-".length));
  return {
    claimId,
    nodeId,
    side: "after",
    path: syntheticPath(index),
    objectId: "e5f60718293a4b5c6d7e8f901234567890123456",
    startLine: 10,
    endLine: 14,
    focus: [],
    provenance: "derived",
  };
}

function areaFor(
  areaIndex: number,
  title: string,
  fileIndexes: readonly number[],
): ReadingArea {
  const prefix = `claim-area-${areaIndex + 1}`;
  const nodeIds = fileIndexes.map(nodeIdOf);
  const participants = fileIndexes.map((fileIndex, position) => ({
    id: `participant-${areaIndex + 1}-${position + 1}`,
    name: `Component${fileIndex + 1}`,
    role: "Carries part of this change",
    changed: true,
    evidenceNodeIds: [nodeIdOf(fileIndex)],
  }));
  const [first, second] = participants;
  return {
    id: `area-${areaIndex + 1}`,
    title,
    summary: statement(
      prefix,
      `${title} is handled by the cited files.`,
      nodeIds,
    ),
    shape: areaShapes[areaIndex % areaShapes.length] ?? "walk",
    participants,
    relationships:
      first !== undefined && second !== undefined
        ? [
            {
              claimId: `${prefix}-relationship-1`,
              id: `relationship-${areaIndex + 1}-1`,
              fromParticipantId: first.id,
              toParticipantId: second.id,
              kind: "calls",
              explanation: `${first.name} calls ${second.name}.`,
              trust: "derived",
              evidenceNodeIds: [
                ...first.evidenceNodeIds,
                ...second.evidenceNodeIds,
              ],
            },
          ]
        : [],
    orderedSteps: nodeIds.map((nodeId, position) =>
      statement(
        `${prefix}-step-${position + 1}`,
        `Step ${position + 1} runs in ${participants[position]?.name ?? "a component"}.`,
        [nodeId],
      ),
    ),
    purposes: [
      statement(
        `${prefix}-purpose-1`,
        `Why ${title} changes.`,
        nodeIds.slice(0, 1),
      ),
    ],
  };
}

function citedClaims(area: ReadingArea): readonly ReadingStatement[] {
  return [
    ...(area.summary === null ? [] : [area.summary]),
    ...area.orderedSteps,
    ...area.purposes,
  ];
}

function reviewAssurances(spec: FakeScenarioSpec): readonly ReadingAssurance[] {
  switch (spec.review.status) {
    case "notRun":
      return [
        {
          kind: "reviewNotRun",
          detail: "The code review was not run.",
          claimId: null,
        },
      ];
    case "tooLarge":
      return [
        {
          kind: "reviewTooLarge",
          detail: "The change was too large for the code review.",
          claimId: null,
        },
      ];
    case "failed":
      return [
        {
          kind: "reviewFailed",
          detail: `The code review failed (${spec.review.failureReason ?? "unknown reason"}).`,
          claimId: null,
        },
      ];
    default:
      return [];
  }
}

export function buildSyntheticScenario(spec: FakeScenarioSpec): FakeScenario {
  const findings = spec.findings ?? [];
  const limitations = spec.limitations ?? [];
  const validationRemovals = spec.validationRemovals ?? [];
  const areaCount = spec.areaTitles.length;
  const coveredIndexes = Array.from(
    { length: spec.coveredFileCount },
    (_, index) => index,
  );
  const areas = spec.areaTitles.map((title, areaIndex) =>
    areaFor(
      areaIndex,
      title,
      coveredIndexes.filter((index) => index % areaCount === areaIndex),
    ),
  );
  const thesis = statement(
    "claim-thesis",
    "This change reworks several components and their callers.",
    [nodeIdOf(0)],
  );
  const findingCitations = findings.map((finding) => {
    const area = areas.find((item) => item.id === finding.areaId);
    return citationFor(
      `finding:${finding.id}`,
      area?.summary?.evidenceNodeIds[0] ?? nodeIdOf(0),
    );
  });
  const citations = [
    citationFor(thesis.claimId, nodeIdOf(0)),
    ...areas.flatMap((area) =>
      citedClaims(area).map((claim) =>
        citationFor(claim.claimId, claim.evidenceNodeIds[0] ?? nodeIdOf(0)),
      ),
    ),
    ...findingCitations,
  ];
  const readingModel: ReadingModel = {
    thesis,
    areas,
    citations,
    evidence: coveredIndexes.map(evidenceAt),
    limitations,
    omissionSummaries: spec.omissionSummaries ?? [],
    assurances: [...defaultAssurances, ...reviewAssurances(spec)],
    findings,
    review: spec.review,
    structural: emptyStructural,
  };

  return {
    completionState:
      limitations.length > 0 ? "completedWithLimitations" : "completed",
    readingModel,
    changedFiles: Array.from({ length: spec.changedFileCount }, (_, index) =>
      changedFileAt(index, spec.changedFileCount, spec.coveredFileCount),
    ),
    facts: [
      {
        kind: "changedFilesCaptured",
        count: spec.changedFileCount,
        detail: null,
      },
      { kind: "correspondenceCandidates", count: 40, detail: null },
      {
        kind: "disclosedEvidenceNodes",
        count: spec.coveredFileCount,
        detail: null,
      },
      {
        kind: "validationRemovals",
        count: validationRemovals.length,
        detail: null,
      },
    ],
    validationRemovals,
    changeContextProvided: spec.changeContextProvided ?? null,
  };
}
