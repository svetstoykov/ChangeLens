use super::validation::deserialize_required_optional;
use crate::analysis::models::ReadingLimitationKind;
use serde::{Deserialize, Serialize};

/// Represents a disclosed reading limitation.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ReadingLimitation {
    /// The kind of limitation.
    pub kind: ReadingLimitationKind,
    /// The repository-relative path the limitation applies to.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub path: Option<String>,
    /// The human-readable limitation.
    pub detail: String,
}
