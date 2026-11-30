use serde::{Deserialize, Serialize};

/// Describes whether the requested side of a file could be read.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisFileState {
    Available,
    Absent,
    Withheld,
    Binary,
    TooLarge,
    Unavailable,
}
