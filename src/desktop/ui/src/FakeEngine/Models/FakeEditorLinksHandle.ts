import type { FakeEditorLinkCall } from "./FakeEditorLinkCall";

export interface FakeEditorLinksHandle {
  readonly getCalls: () => readonly FakeEditorLinkCall[];
  readonly clearCalls: () => void;
}

declare global {
  interface Window {
    __changelensFakeEditorLinks?: FakeEditorLinksHandle;
  }
}
