use crate::analysis::models::validation::{
    deserialize_non_blank, deserialize_repository_id, deserialize_revision,
};
use serde::{Deserialize, Serialize};

/// Represents the immutable accepted repository identity in an analysis summary.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct AnalysisRepository {
    /// The ChangeLens-generated repository identifier.
    #[serde(deserialize_with = "deserialize_repository_id")]
    pub repository_id: String,
    /// The repository display name.
    #[serde(deserialize_with = "deserialize_non_blank")]
    pub display_name: String,
    /// The canonical absolute worktree path.
    #[serde(deserialize_with = "deserialize_non_blank")]
    pub canonical_path: String,
    /// The repository HEAD at capture time.
    #[serde(deserialize_with = "deserialize_revision")]
    pub head: String,
}
