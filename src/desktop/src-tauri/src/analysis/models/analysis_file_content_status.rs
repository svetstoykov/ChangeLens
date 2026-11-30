use serde::{Deserialize, Serialize};

/// Describes how a file read relates to the change; `Unchanged` marks a cited file the change did not touch.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisFileContentStatus {
    Added,
    Modified,
    Deleted,
    Renamed,
    TypeChanged,
    Unchanged,
}
