use serde::{Deserialize, Serialize};

/// Identifies which side of a change a file read targets.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisFileSide {
    Before,
    After,
}
