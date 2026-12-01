import type { ValidationRemovalScope } from "../../Analysis/Models/ValidationRemovalScope";

export function describeValidationRemovalScope(
  scope: ValidationRemovalScope,
): string {
  switch (scope) {
    case "track":
      return "Track";
    case "participant":
      return "Participant";
    case "relationship":
      return "Relationship";
    case "statement":
      return "Statement";
    case "finding":
      return "Finding";
  }
}
