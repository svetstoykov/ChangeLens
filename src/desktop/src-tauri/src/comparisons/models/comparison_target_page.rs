use crate::comparisons::ComparisonTarget;
use crate::comparisons::models::validation::{
    deserialize_count, deserialize_optional_ref_name, deserialize_required_optional,
    deserialize_token,
};
use serde::{Deserialize, Serialize};

/// Represents one bounded page of available comparison targets.
#[derive(Clone, Debug, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ComparisonTargetPage {
    /// The targets in deterministic display order.
    pub targets: Vec<ComparisonTarget>,
    /// The conservative default target, when available.
    #[serde(deserialize_with = "deserialize_required_optional")]
    pub suggested_target: Option<ComparisonTarget>,
    /// The cursor for a later page, when more supported targets remain.
    #[serde(deserialize_with = "deserialize_optional_ref_name")]
    pub next_cursor: Option<String>,
    /// The immutable target-set identity paired with cursors.
    #[serde(deserialize_with = "deserialize_token")]
    pub target_set_token: String,
    /// The count of discovered targets excluded as unsupported.
    #[serde(deserialize_with = "deserialize_count")]
    pub unsupported_target_count: u32,
}
