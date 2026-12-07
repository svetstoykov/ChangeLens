import type { ReadingRelatedTestFile } from "../../Analysis/Models/ReadingRelatedTestFile";
import type { ReadingRepositoryProfile } from "../../Analysis/Models/ReadingRepositoryProfile";
import type { ReadingStructure } from "../../Analysis/Models/ReadingStructure";
import type { OverviewAreaTests } from "../Models/OverviewAreaTests";
import type { OverviewStructural } from "../Models/OverviewStructural";

/** Builds the compact, calm stack label the overview shows above the areas. */
export function formatRepositoryStack(
  profile: ReadingRepositoryProfile,
): string | null {
  const tokens: string[] = [];
  const seen = new Set<string>();
  const add = (token: string): void => {
    const trimmed = token.trim();
    if (trimmed.length === 0 || seen.has(trimmed)) return;
    seen.add(trimmed);
    tokens.push(trimmed);
  };

  for (const ecosystem of profile.ecosystems) {
    const runtimes = ecosystem.runtimes;
    const runtimeIsTheName =
      runtimes.length > 0 &&
      runtimes.every((runtime) =>
        runtime.toLowerCase().startsWith(ecosystem.name.toLowerCase()),
      );
    if (ecosystem.name.length > 0 && runtimes.length > 0) {
      add(
        runtimeIsTheName
          ? runtimes.join(", ")
          : `${ecosystem.name} (${runtimes.join(", ")})`,
      );
    } else if (ecosystem.name.length > 0) {
      add(ecosystem.name);
    } else if (runtimes.length > 0) {
      add(runtimes.join(", "));
    }
    for (const framework of ecosystem.frameworks) add(framework);
    for (const testFramework of ecosystem.testFrameworks) add(testFramework);
  }

  return tokens.length === 0 ? null : tokens.join(" · ");
}

/** Projects the run's structural evidence into the shared overview summary. */
export function projectStructuralSummary(
  structure: ReadingStructure,
): OverviewStructural {
  return {
    status: structure.status,
    stackLabel: formatRepositoryStack(structure.repositoryProfile),
    unsupportedChangedFileCount: structure.unsupportedChangedFileCount,
    relatedTestFileCount: structure.relatedTests.totalLinkedFiles,
    relatedTestCaseCount: structure.relatedTests.totalLinkedCases,
    relatedTestsTruncated: structure.relatedTests.truncated,
    citationSymbolCount: structure.citationSymbols.length,
  };
}

/** Returns the linked tests of one area, or every linked test for an all-areas scope. */
export function listRelatedTestsForArea(
  structure: ReadingStructure,
  areaId: string,
): readonly ReadingRelatedTestFile[] {
  return structure.relatedTests.files.filter((file) =>
    file.areaIds.includes(areaId),
  );
}

/** Returns linked tests that no area owns, so they can appear under Unexplained files. */
export function listUnexplainedRelatedTests(
  structure: ReadingStructure,
): readonly ReadingRelatedTestFile[] {
  return structure.relatedTests.files.filter(
    (file) => file.areaIds.length === 0,
  );
}

/** Counts linked test cases across the given files. */
export function countRelatedTestCases(
  files: readonly ReadingRelatedTestFile[],
): number {
  return files.reduce((total, file) => total + file.testCases.length, 0);
}

/** Summarises one area's static test evidence for its overview card. */
export function projectAreaTests(
  structure: ReadingStructure,
  areaId: string,
): OverviewAreaTests {
  if (structure.status === "notAnalyzed") {
    return { state: "unknown", fileCount: 0, caseCount: 0 };
  }
  if (structure.status === "noSupportedLanguages") {
    return { state: "unsupported", fileCount: 0, caseCount: 0 };
  }
  const files = listRelatedTestsForArea(structure, areaId);
  const state =
    files.length > 0
      ? "linked"
      : structure.relatedTests.truncated
        ? "truncated"
        : "none";
  return {
    state,
    fileCount: files.length,
    caseCount: countRelatedTestCases(files),
  };
}

/** Describes the structural state for the overview coverage line. */
export function describeStructuralCoverage(
  structural: OverviewStructural,
): string {
  switch (structural.status) {
    case "notAnalyzed":
      return "Structural evidence: Unknown — not analyzed";
    case "noSupportedLanguages":
      return "Language not supported for symbol or test extraction";
    case "analyzed":
    case "partialLanguages":
      if (structural.relatedTestCaseCount > 0) {
        return `${structural.relatedTestCaseCount} related ${
          structural.relatedTestCaseCount === 1 ? "test" : "tests"
        } linked (static)`;
      }
      return structural.relatedTestsTruncated
        ? "No linked tests in the published list (the run's linked-test list is truncated, so linked tests may be missing; static analysis only, and tests were not run)"
        : "No directly linked tests found (static analysis only; indirect or runtime tests may exist, and tests were not run)";
  }
}

/** Describes the partial-language gap as a separate slate note. */
export function describeUnsupportedLanguages(
  structural: OverviewStructural,
): string | null {
  if (
    structural.status !== "partialLanguages" ||
    structural.unsupportedChangedFileCount === 0
  ) {
    return null;
  }
  return `${structural.unsupportedChangedFileCount} changed ${
    structural.unsupportedChangedFileCount === 1 ? "file uses" : "files use"
  } languages not supported for symbol or test extraction.`;
}

/** Describes a truncated linked-test list as a separate slate note. */
export function describeTruncatedTests(
  structural: OverviewStructural,
): string | null {
  return structural.relatedTestsTruncated
    ? "The run's linked-test list is truncated; some linked test files may be missing."
    : null;
}

/** A short structural summary for the collapsible checks header. */
export function describeStructuralChecksSummary(
  structural: OverviewStructural,
): string {
  switch (structural.status) {
    case "notAnalyzed":
      return "Structural evidence not analyzed";
    case "noSupportedLanguages":
      return "No supported languages for symbols or tests";
    case "analyzed":
    case "partialLanguages":
      return structural.relatedTestCaseCount > 0
        ? `${structural.relatedTestCaseCount} related ${
            structural.relatedTestCaseCount === 1 ? "test" : "tests"
          } linked (static)`
        : structural.relatedTestsTruncated
          ? "No linked tests in the published list (truncated)"
          : "No directly linked tests";
  }
}
