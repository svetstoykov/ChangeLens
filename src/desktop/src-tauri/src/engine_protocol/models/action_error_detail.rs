use crate::engine_protocol::OperationErrorType;
use serde::{Deserialize, Serialize};

/// Represents one ordered error reported for a failed engine action.
#[derive(Clone, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct ActionErrorDetail {
    /// The error category.
    #[serde(rename = "type")]
    pub error_type: OperationErrorType,
    /// The stable, domain-qualified error code.
    pub code: String,
    /// The human-readable error message.
    pub message: String,
}

impl ActionErrorDetail {
    pub(crate) fn new(
        error_type: OperationErrorType,
        code: impl Into<String>,
        message: impl Into<String>,
    ) -> Self {
        Self {
            error_type,
            code: code.into(),
            message: message.into(),
        }
    }

    pub(crate) fn is_valid(&self) -> bool {
        !self.code.trim().is_empty() && !self.message.trim().is_empty()
    }
}
