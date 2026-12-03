export type FakeEditorLinkCall =
  | {
      readonly kind: "openInVsCode";
      readonly repositoryPath: string;
      readonly path: string;
      readonly line: number;
    }
  | {
      readonly kind: "copyPathLine";
      readonly text: string;
    };
