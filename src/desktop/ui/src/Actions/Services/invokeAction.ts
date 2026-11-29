import { invoke, type InvokeArgs } from "@tauri-apps/api/core";
import { normalizeActionError } from "./normalizeActionError";

export async function invokeAction<T>(
  command: string,
  args?: InvokeArgs,
): Promise<T> {
  try {
    return await invoke<T>(command, args);
  } catch (error: unknown) {
    throw normalizeActionError(error);
  }
}
