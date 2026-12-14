export interface FakeProviderCallsHandle {
  readonly getCalls: () => readonly string[];
  readonly clearCalls: () => void;
}

declare global {
  interface Window {
    __changelensFakeProviderCalls?: FakeProviderCallsHandle;
  }
}
