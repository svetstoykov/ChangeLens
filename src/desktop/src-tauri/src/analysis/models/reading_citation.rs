use super::validation::{deserialize_line, deserialize_revision};
use crate::analysis::models::{ReadingFocusRange, ReadingSide, ReadingTrust};
use serde::{Deserialize, Serialize};

/// Represents a citation that anchors a claim to a source location.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingCitation {
    /// The identifier of the claim this item supports.
    pub claim_id: String,
    /// The identifier of the cited evidence node.
    pub node_id: String,
    /// The side of the comparison the evidence comes from.
    pub side: ReadingSide,
    /// The repository-relative path.
    pub path: String,
    /// The Git object identifier of the cited content.
    #[serde(deserialize_with = "deserialize_revision")]
    pub object_id: String,
    /// The first line of the range, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub start_line: u32,
    /// The last line of the range, one-based.
    #[serde(deserialize_with = "deserialize_line")]
    pub end_line: u32,
    /// The range to focus on within the cited lines.
    pub focus: Vec<ReadingFocusRange>,
    /// Where the citation came from.
    pub provenance: ReadingTrust,
}
