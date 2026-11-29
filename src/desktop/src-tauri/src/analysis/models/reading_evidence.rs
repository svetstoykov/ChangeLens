use super::validation::deserialize_line;
use crate::analysis::models::ReadingSide;
use serde::{Deserialize, Serialize};

/// Represents a single disclosed evidence excerpt in the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingEvidence {
    /// The identifier of the evidence node.
    pub node_id: String,
    /// The repository-relative path.
    pub path: String,
    /// The side of the comparison the evidence comes from.
    pub side: ReadingSide,
    /// The first evidence line, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    /// The last evidence line, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
    /// Whether the file is changed by the comparison.
    pub is_changed_file: bool,
    /// Whether the text was redacted.
    pub is_redacted: bool,
    /// Whether the text was truncated.
    pub is_truncated: bool,
    /// The evidence text.
    pub text: String,
}
