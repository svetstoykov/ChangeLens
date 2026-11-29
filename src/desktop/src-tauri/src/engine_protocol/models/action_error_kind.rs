use serde::{Deserialize, Serialize};

/// Defines where a failed engine action failed.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ActionErrorKind {
    /// The engine ran the action and reported operation errors.
    Operation,
    /// The engine process could not be started, reached, or kept alive.
    Transport,
    /// The engine response did not match the versioned protocol.
    Protocol,
    /// The desktop failed for a reason outside the engine exchange.
    Unexpected,
}
