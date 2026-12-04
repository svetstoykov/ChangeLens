import { invokeAction } from "../../Actions/Services/invokeAction";
import { openInVsCodeCommand } from "../Constants/editorLinkConstants";

export function formatPathLine(path: string, line: number): string {
  return `${path}:${line}`;
}

export async function copyPathLine(
  path: string,
  line: number,
): Promise<string> {
  const value = formatPathLine(path, line);
  if (
    typeof navigator === "undefined" ||
    navigator.clipboard === undefined ||
    typeof navigator.clipboard.writeText !== "function"
  ) {
    throw new Error("Clipboard access is unavailable in this environment.");
  }
  await navigator.clipboard.writeText(value);
  return value;
}

export async function openInVsCode(
  repositoryPath: string,
  path: string,
  line: number,
): Promise<void> {
  await invokeAction<null>(openInVsCodeCommand, {
    repositoryPath,
    path,
    line,
  });
}
