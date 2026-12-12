import type { ReadingRelatedTestCase } from "./ReadingRelatedTestCase";
import type { ReadingRelatedTestLinkKind } from "./ReadingRelatedTestLinkKind";
import type { ReadingTestFramework } from "./ReadingTestFramework";

export interface ReadingRelatedTestFile {
  readonly path: string;
  readonly objectId: string;
  readonly language:
    | "csharp"
    | "typescript"
    | "javascript"
    | "python"
    | "go"
    | "rust"
    | "java"
    | "kotlin"
    | "c"
    | "cpp"
    | "php"
    | "ruby"
    | "scala"
    | "bash"
    | "powershell"
    | "fsharp";
  readonly testFramework: ReadingTestFramework | null;
  readonly linkKinds: readonly ReadingRelatedTestLinkKind[];
  readonly linkedChangedPaths: readonly string[];
  readonly linkedSymbols: readonly string[];
  readonly areaIds: readonly string[];
  readonly testCases: readonly ReadingRelatedTestCase[];
}
