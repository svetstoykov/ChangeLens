use serde::{Deserialize, Serialize};

/// Describes how a file changed between the compared revisions.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisChangedFileStatus {
    Added,
    Modified,
    Deleted,
    Renamed,
    TypeChanged,
}
