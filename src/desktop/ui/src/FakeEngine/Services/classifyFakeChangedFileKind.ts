import type { AnalysisChangedFileKind } from "../../Analysis/Models/AnalysisChangedFileKind";

type SupportedCodeLanguage =
  | "csharp"
  | "typescript"
  | "javascript"
  | "python"
  | "go"
  | "rust"
  | "java"
  | "c"
  | "cpp"
  | "php"
  | "ruby"
  | "scala"
  | "bash"
  | "kotlin"
  | "fsharp"
  | "powershell";

const extensionLanguages: Readonly<Record<string, SupportedCodeLanguage>> = {
  ".cs": "csharp",
  ".ts": "typescript",
  ".tsx": "typescript",
  ".js": "javascript",
  ".jsx": "javascript",
  ".mjs": "javascript",
  ".cjs": "javascript",
  ".py": "python",
  ".go": "go",
  ".rs": "rust",
  ".java": "java",
  ".c": "c",
  ".cpp": "cpp",
  ".cc": "cpp",
  ".cxx": "cpp",
  ".hpp": "cpp",
  ".hh": "cpp",
  ".hxx": "cpp",
  ".h": "cpp",
  ".php": "php",
  ".rb": "ruby",
  ".rake": "ruby",
  ".gemspec": "ruby",
  ".scala": "scala",
  ".sc": "scala",
  ".sh": "bash",
  ".bash": "bash",
  ".bats": "bash",
  ".kt": "kotlin",
  ".kts": "kotlin",
  ".fs": "fsharp",
  ".fsx": "fsharp",
  ".fsi": "fsharp",
  ".ps1": "powershell",
  ".psm1": "powershell",
  ".psd1": "powershell",
};

const testDirectoryNames = new Set(["tests", "test", "__tests__"]);
const benchmarkDirectoryNames = new Set(["bench", "benchmark", "benchmarks"]);

function isDockerfile(fileNameLower: string): boolean {
  return (
    fileNameLower === "dockerfile" ||
    fileNameLower === "containerfile" ||
    fileNameLower.startsWith("dockerfile.") ||
    fileNameLower.endsWith(".dockerfile")
  );
}

function codeLanguageForPath(fileName: string): SupportedCodeLanguage | null {
  const lower = fileName.toLowerCase();
  if (isDockerfile(lower)) return null;
  const dot = lower.lastIndexOf(".");
  if (dot >= 0) {
    const language = extensionLanguages[lower.slice(dot)];
    if (language !== undefined) return language;
  }
  return lower === "gemfile" ? "ruby" : null;
}

function endsWithAny(value: string, suffixes: readonly string[]): boolean {
  return suffixes.some((suffix) => value.endsWith(suffix));
}

function isTestPath(
  language: SupportedCodeLanguage,
  directories: readonly string[],
  fileName: string,
): boolean {
  const fileNameLower = fileName.toLowerCase();
  if (language === "powershell") {
    return fileNameLower.endsWith(".tests.ps1");
  }

  for (let index = 0; index < directories.length; index += 1) {
    const segment = directories[index];
    if (segment === undefined) continue;
    const segmentLower = segment.toLowerCase();
    const previous = index > 0 ? directories[index - 1] : undefined;
    if (
      testDirectoryNames.has(segmentLower) ||
      segmentLower.endsWith(".tests") ||
      (language === "kotlin" &&
        previous !== undefined &&
        previous.toLowerCase() === "src" &&
        segmentLower === "androidtest") ||
      (language === "ruby" && segmentLower === "spec")
    ) {
      return true;
    }
  }

  switch (language) {
    case "csharp":
      return endsWithAny(fileNameLower, ["tests.cs", "test.cs"]);
    case "typescript":
    case "javascript":
      return (
        fileNameLower.includes(".test.") || fileNameLower.includes(".spec.")
      );
    case "python":
      return (
        fileNameLower.startsWith("test_") || fileNameLower.endsWith("_test.py")
      );
    case "go":
      return fileNameLower.endsWith("_test.go");
    case "rust":
      return (
        fileNameLower.endsWith(".rs") &&
        directories.some((segment) => segment.toLowerCase() === "tests")
      );
    case "java":
      return (
        endsWithAny(fileNameLower, ["test.java", "tests.java", "it.java"]) ||
        fileNameLower.startsWith("test")
      );
    case "c":
      return (
        endsWithAny(fileNameLower, ["_test.c", "_tests.c"]) ||
        fileNameLower.startsWith("test_")
      );
    case "cpp":
      return (
        endsWithAny(fileNameLower, [
          "_test.cc",
          "_test.cpp",
          "_unittest.cc",
          "test.cpp",
          "_tests.cpp",
        ]) ||
        (fileNameLower.endsWith(".cpp") && fileNameLower.startsWith("test_"))
      );
    case "php":
      return fileNameLower.endsWith("test.php");
    case "ruby":
      return (
        endsWithAny(fileNameLower, ["_spec.rb", "_test.rb"]) ||
        (fileNameLower.endsWith(".rb") && fileNameLower.startsWith("test_"))
      );
    case "scala":
      return endsWithAny(fileNameLower, [
        "spec.scala",
        "suite.scala",
        "test.scala",
        "tests.scala",
      ]);
    case "bash":
      return fileNameLower.endsWith(".bats");
    case "kotlin":
      return endsWithAny(fileNameLower, ["test.kt", "tests.kt", "spec.kt"]);
    case "fsharp":
      return endsWithAny(fileNameLower, ["tests.fs", "test.fs"]);
  }
}

function isBenchmarkPath(
  directories: readonly string[],
  fileName: string,
): boolean {
  for (const segment of directories) {
    const segmentLower = segment.toLowerCase();
    if (
      benchmarkDirectoryNames.has(segmentLower) ||
      segmentLower.endsWith(".benchmark") ||
      segmentLower.endsWith(".benchmarks")
    ) {
      return true;
    }
  }

  const dot = fileName.lastIndexOf(".");
  const stem = dot >= 0 ? fileName.slice(0, dot) : fileName;
  const stemLower = stem.toLowerCase();
  return endsWithAny(stemLower, ["benchmark", "benchmarks", "_bench"]);
}

/**
 * Classifies a repository-relative path using the engine's changed-file kind
 * rules so fake scenarios return the same shape as the real engine.
 */
export function classifyFakeChangedFileKind(
  path: string,
): AnalysisChangedFileKind {
  const segments = path.split(/[/\\]+/).filter((segment) => segment.length > 0);
  const fileName = segments[segments.length - 1];
  if (fileName === undefined) return "code";

  const language = codeLanguageForPath(fileName);
  if (language === null) return "code";

  const directories = segments.slice(0, -1);
  if (isTestPath(language, directories, fileName)) return "test";
  return isBenchmarkPath(directories, fileName) ? "benchmark" : "code";
}
