use super::validation::deserialize_line;
use serde::{Deserialize, Serialize};

/// Represents one highlighted focus range within a citation.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingFocusRange {
    pub node_id: String,
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
}
