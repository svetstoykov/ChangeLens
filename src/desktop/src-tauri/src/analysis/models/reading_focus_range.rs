use super::validation::deserialize_line;
use serde::{Deserialize, Serialize};

/// Represents one highlighted focus range within a citation.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingFocusRange {
    /// The identifier of the evidence node the range belongs to.
    pub node_id: String,
    /// The first focused line, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    /// The last focused line, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
}
