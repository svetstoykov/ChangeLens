import type { AnalysisChangedFile } from "../../Analysis/Models/AnalysisChangedFile";
import type { AnalysisFileContent } from "../../Analysis/Models/AnalysisFileContent";
import type { AnalysisFileStatus } from "../../Analysis/Models/AnalysisFileStatus";
import type { ReadingEvidence } from "../../Analysis/Models/ReadingEvidence";
import type { ReadingModel } from "../../Analysis/Models/ReadingModel";
import type { ReadingRelatedTestFile } from "../../Analysis/Models/ReadingRelatedTestFile";
import type { ReadingSide } from "../../Analysis/Models/ReadingSide";

function placeSnippets(snippets: readonly ReadingEvidence[]): string {
  const lines: string[] = [];
  for (const snippet of snippets) {
    snippet.text.split("\n").forEach((line, offset) => {
      const index = snippet.startLine - 1 + offset;
      while (lines.length <= index) lines.push("");
      lines[index] = line;
    });
  }
  return lines.join("\n");
}

function testCaseLine(
  language: ReadingRelatedTestFile["language"],
  name: string,
): string {
  switch (language) {
    case "csharp":
      return `    [Fact] public void ${name}()`;
    case "typescript":
    case "javascript":
      return `test("${name}", () => {`;
    case "python":
      return `def ${name}():`;
    case "go":
      return `func ${name}(t *testing.T) {`;
    case "rust":
      return `fn ${name}() {`;
    case "java":
      return `    @Test void ${name}() {`;
    case "kotlin":
      return `    test("${name}") {`;
    case "cpp":
      return `TEST(NameTest, ${name}) {`;
    case "ruby":
      return `  it "${name}" do`;
    case "powershell":
      return `It "${name}" {`;
    case "c":
      return `void ${name}(void) {`;
    case "php":
      return `public function test${name}(): void`;
    case "scala":
      return `  test("${name}") {`;
    case "bash":
      return `${name}() {`;
    case "fsharp":
      return `testCase "${name}" <| fun _ ->`;
  }
}

function placeRelatedTestCases(file: ReadingRelatedTestFile): string {
  const lines: string[] = [
    `// ${file.path}`,
    `// Static linked test file shown by the ChangeLens browser harness.`,
    "",
  ];
  for (const testCase of file.testCases) {
    const index = testCase.line - 1;
    while (lines.length <= index) lines.push("");
    lines[index] = testCaseLine(file.language, testCase.name);
  }
  return lines.join("\n");
}

/**
 * Builds file content for a scenario run from the evidence the model quotes:
 * each snippet sits at its own line numbers and the other lines are blank.
 * Unchanged related test files are served from their parsed test cases.
 * Returns null when the path is neither a changed file, cited evidence, nor a
 * linked test file.
 */
export function composeScenarioFileContent(
  model: ReadingModel,
  changedFiles: readonly AnalysisChangedFile[],
  path: string,
  side: ReadingSide,
): AnalysisFileContent | null {
  const changed = changedFiles.find(
    (file) =>
      file.path === path || (side === "before" && file.previousPath === path),
  );
  const cited = model.evidence.filter((item) => item.path === path);
  const relatedTest = model.structural.relatedTests.files.find(
    (file) => file.path === path,
  );
  if (
    changed === undefined &&
    cited.length === 0 &&
    relatedTest === undefined
  ) {
    return null;
  }

  if (
    changed === undefined &&
    cited.length === 0 &&
    relatedTest !== undefined
  ) {
    return {
      path,
      previousPath: null,
      status: "unchanged",
      side,
      state: "available",
      text: placeRelatedTestCases(relatedTest),
      redactedLineCount: 0,
      changedLines: null,
      exceededAnalysisBlobLimit: false,
    };
  }

  const status: AnalysisFileStatus = changed?.status ?? "unchanged";
  const isAbsent =
    side === "before" ? status === "added" : status === "deleted";
  const isWithheld = changed?.withheld === true;
  const pathLimitations = model.limitations.filter(
    (limitation) =>
      limitation.kind === "fileNotRead" &&
      (limitation.path === path || limitation.path === changed?.path),
  );
  const isBinary = pathLimitations.some((limitation) =>
    limitation.detail.toLowerCase().includes("binary"),
  );
  const exceededAnalysisBlobLimit = pathLimitations.some((limitation) => {
    const detail = limitation.detail.toLowerCase();
    return (
      detail.includes("blob bound") || detail.includes("analysis size limit")
    );
  });
  const snippets = cited.filter((item) => item.side === side);
  const state = isAbsent
    ? "absent"
    : isWithheld
      ? "withheld"
      : isBinary
        ? "binary"
        : exceededAnalysisBlobLimit
          ? "tooLarge"
          : "available";
  const text =
    state !== "available"
      ? null
      : snippets.length > 0
        ? placeSnippets(snippets)
        : `// ${path}: no quoted lines were captured for this side.`;
  return {
    path: changed?.path ?? path,
    previousPath: changed?.previousPath ?? null,
    status,
    side,
    state,
    text,
    redactedLineCount: 0,
    changedLines:
      side === "after" && state === "available"
        ? snippets
            .filter((item) => item.isChangedFile)
            .map((item) => ({
              startLine: item.startLine,
              endLine: item.endLine,
            }))
        : null,
    exceededAnalysisBlobLimit,
  };
}
