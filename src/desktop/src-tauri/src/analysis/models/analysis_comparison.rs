use crate::analysis::models::validation::{
    deserialize_ref_name, deserialize_revision, deserialize_token,
};
use serde::{Deserialize, Serialize};

/// Represents the immutable accepted comparison identity in an analysis summary.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisComparison {
    /// The accepted comparison target ref.
    #[serde(deserialize_with = "deserialize_ref_name")]
    pub target: String,
    /// The full object revision the target resolved to.
    #[serde(deserialize_with = "deserialize_revision")]
    pub target_revision: String,
    /// The opaque token that proves the comparison is still current.
    #[serde(deserialize_with = "deserialize_token")]
    pub freshness_token: String,
}
