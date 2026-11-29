use crate::analysis::models::ReadingTrust;
use serde::{Deserialize, Serialize};

/// Represents a claim statement within the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingStatement {
    /// The identifier of the claim this item supports.
    pub claim_id: String,
    /// The statement text.
    pub text: String,
    /// How far the statement can be trusted.
    pub trust: ReadingTrust,
    /// The identifiers of the supporting evidence nodes.
    pub evidence_node_ids: Vec<String>,
}
