import type { ReadingShape } from "../../Analysis/Models/ReadingShape";

/** Names how an area is laid out, such as "Walkthrough". */
export function describeReadingShape(shape: ReadingShape): string {
  switch (shape) {
    case "walk":
      return "Walkthrough";
    case "participantMap":
      return "Participant map";
    case "purposeCards":
      return "Purposes";
    case "participantList":
      return "Participants";
  }
}
