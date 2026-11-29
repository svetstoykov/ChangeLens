import { actionErrorCodes } from "../Constants/actionErrorCodes";
import type { ActionError } from "../Models/ActionError";

export function isLocalStateError(error: ActionError): boolean {
  return error.errors.some((detail) =>
    detail.code.startsWith(actionErrorCodes.localStatePrefix),
  );
}
