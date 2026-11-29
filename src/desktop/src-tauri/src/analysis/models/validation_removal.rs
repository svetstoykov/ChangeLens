use crate::analysis::models::ValidationRemovalScope;
use serde::{Deserialize, Serialize};

/// Represents a validation removal recorded against a reading entity.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ValidationRemoval {
    /// The scope the removal applied to.
    pub scope: ValidationRemovalScope,
    /// The identifier of the removed item.
    pub id: String,
    /// The reason the item was removed.
    pub reason: String,
}
