use crate::analysis::models::ReadingTrust;
use serde::{Deserialize, Serialize};

/// Represents a directed relationship between two participants in a reading area.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingRelationship {
    /// The identifier of the claim this item supports.
    pub claim_id: String,
    /// The stable relationship identifier.
    pub id: String,
    /// The identifier of the source participant.
    pub from_participant_id: String,
    /// The identifier of the target participant.
    pub to_participant_id: String,
    /// The kind of relationship.
    pub kind: String,
    /// The explanation of the relationship.
    pub explanation: String,
    /// How far the statement can be trusted.
    pub trust: ReadingTrust,
    /// The identifiers of the supporting evidence nodes.
    pub evidence_node_ids: Vec<String>,
}
