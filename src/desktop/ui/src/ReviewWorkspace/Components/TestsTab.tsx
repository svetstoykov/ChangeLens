import type { ReadingRelatedTestFile } from "../../Analysis/Models/ReadingRelatedTestFile";
import type { ReadingStructure } from "../../Analysis/Models/ReadingStructure";
import type { TestsScope } from "../Models/TestsScope";
import {
  countRelatedTestCases,
  listRelatedTestsForArea,
  listUnexplainedRelatedTests,
} from "../Services/projectStructuralSummary";
import { pluralize } from "../Services/pluralize";

export interface TestsTabProps {
  readonly structural: ReadingStructure;
  readonly scope: TestsScope;
  readonly onOpenTest: (path: string, line: number) => void;
}

interface LinkTag {
  readonly key: string;
  readonly label: string;
}

const staticOnlyNote = "Static links only; tests were not run";
const emptyTestsText =
  "No directly linked tests found (static analysis only; indirect or runtime tests may exist, and tests were not run).";
const truncatedEmptyTestsText =
  "No linked tests in the published list (the run's linked-test list is truncated, so linked tests may be missing; static analysis only, and tests were not run).";
const unsupportedText = "Language not supported for symbol or test extraction";
const notAnalyzedText = "Structural evidence: Unknown — not analyzed";

function relatedTestsForScope(
  structural: ReadingStructure,
  scope: TestsScope,
): readonly ReadingRelatedTestFile[] {
  switch (scope.kind) {
    case "area":
      return listRelatedTestsForArea(structural, scope.areaId);
    case "unexplained":
      return listUnexplainedRelatedTests(structural);
    case "all":
      return structural.relatedTests.files;
  }
}

function linkTagsOf(file: ReadingRelatedTestFile): readonly LinkTag[] {
  const tags: LinkTag[] = [];
  if (file.linkKinds.includes("changed")) {
    tags.push({ key: "changed", label: "Changed" });
  }
  if (file.linkKinds.includes("symbolReference")) {
    if (file.linkedSymbols.length === 0) {
      tags.push({ key: "symbol", label: "References a symbol" });
    } else {
      for (const symbol of file.linkedSymbols) {
        tags.push({ key: `symbol:${symbol}`, label: `References ${symbol}` });
      }
    }
  }
  if (file.linkKinds.includes("filenameMatch")) {
    tags.push({ key: "filename", label: "Filename match" });
  }
  return tags;
}

function firstLineOf(file: ReadingRelatedTestFile): number {
  return file.testCases[0]?.line ?? 1;
}

export function TestsTab({ structural, scope, onOpenTest }: TestsTabProps) {
  if (structural.status === "notAnalyzed") {
    return (
      <div className="tests-tab">
        <p className="unknown-state">{notAnalyzedText}</p>
      </div>
    );
  }

  if (structural.status === "noSupportedLanguages") {
    return (
      <div className="tests-tab">
        <p className="unknown-state">{unsupportedText}</p>
      </div>
    );
  }

  const files = relatedTestsForScope(structural, scope);
  const caseCount = countRelatedTestCases(files);

  if (files.length === 0) {
    return (
      <div className="tests-tab">
        <p className="unknown-state">
          {structural.relatedTests.truncated
            ? truncatedEmptyTestsText
            : emptyTestsText}
        </p>
        {structural.status === "partialLanguages" ? (
          <p className="tests-tab-note">
            {structural.unsupportedChangedFileCount} changed{" "}
            {pluralize(
              structural.unsupportedChangedFileCount,
              "file uses",
              "files use",
            )}{" "}
            languages not supported for symbol or test extraction.
          </p>
        ) : null}
        <p className="tests-tab-note">{staticOnlyNote}</p>
      </div>
    );
  }

  return (
    <div className="tests-tab">
      <p className="tests-caption">
        {files.length} linked test {pluralize(files.length, "file", "files")} ·{" "}
        {caseCount} test {pluralize(caseCount, "case", "cases")} (static)
      </p>
      <p className="tests-tab-note">{staticOnlyNote}</p>
      {structural.status === "partialLanguages" ? (
        <p className="tests-tab-note">
          {structural.unsupportedChangedFileCount} changed{" "}
          {pluralize(
            structural.unsupportedChangedFileCount,
            "file uses",
            "files use",
          )}{" "}
          languages not supported for symbol or test extraction.
        </p>
      ) : null}
      {structural.relatedTests.truncated ? (
        <p className="unknown-label">
          The run&apos;s linked-test list is truncated; some linked test files
          may be missing.
        </p>
      ) : null}
      <ul className="test-file-list">
        {files.map((file) => (
          <li key={file.path} className="test-file">
            <div className="test-file-header">
              <button
                type="button"
                className="test-file-open"
                title={`Open ${file.path}:${firstLineOf(file)}`}
                onClick={() => onOpenTest(file.path, firstLineOf(file))}
              >
                <code>{file.path}</code>
              </button>
              <span className="test-file-language">
                {file.testFramework ?? file.language}
              </span>
            </div>
            {file.linkKinds.length === 0 ? null : (
              <ul className="test-link-tags" aria-label="Static link basis">
                {linkTagsOf(file).map((tag) => (
                  <li key={tag.key} className="test-link-tag">
                    {tag.label}
                  </li>
                ))}
              </ul>
            )}
            {file.testCases.length === 0 ? (
              <p className="test-file-empty">No parsed test cases.</p>
            ) : (
              <ul className="test-case-list">
                {file.testCases.map((testCase) => (
                  <li key={`${testCase.line}:${testCase.name}`}>
                    <button
                      type="button"
                      className="test-case"
                      title={`Open ${file.path}:${testCase.line}`}
                      onClick={() => onOpenTest(file.path, testCase.line)}
                    >
                      <code className="test-case-name">{testCase.name}</code>
                      <span className="test-case-line">:{testCase.line}</span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </li>
        ))}
      </ul>
    </div>
  );
}
