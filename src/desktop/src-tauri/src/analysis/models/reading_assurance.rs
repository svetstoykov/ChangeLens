use super::validation::deserialize_required_optional;
use crate::analysis::models::ReadingAssuranceKind;
use serde::{Deserialize, Serialize};

/// Represents a disclosed verification assurance gap in the reading model.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingAssurance {
    /// The kind of assurance.
    pub kind: ReadingAssuranceKind,
    /// The human-readable assurance.
    pub detail: String,
    /// The identifier of the claim this item supports.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub claim_id: Option<String>,
}
