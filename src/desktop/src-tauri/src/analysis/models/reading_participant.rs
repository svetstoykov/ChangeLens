use serde::{Deserialize, Serialize};

/// Represents a participant in a reading area.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingParticipant {
    /// The stable participant identifier.
    pub id: String,
    /// The display name.
    pub name: String,
    /// The role of the participant in the area.
    pub role: String,
    /// Whether the participant is changed by the comparison.
    pub changed: bool,
    /// The identifiers of the supporting evidence nodes.
    pub evidence_node_ids: Vec<String>,
}
