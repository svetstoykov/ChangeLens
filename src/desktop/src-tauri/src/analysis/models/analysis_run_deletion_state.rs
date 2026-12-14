use serde::{Deserialize, Serialize};

/// Defines the fixed state returned when an analysis run was deleted.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisRunDeletionState {
    /// The run and its dependent rows were deleted.
    Deleted,
}
