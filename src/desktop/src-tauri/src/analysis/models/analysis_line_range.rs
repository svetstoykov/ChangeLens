use super::validation::deserialize_line;
use serde::{Deserialize, Serialize};

/// Represents one inclusive range of changed lines, one-based.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisLineRange {
    /// The first line of the range.
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    /// The last line of the range.
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
}
