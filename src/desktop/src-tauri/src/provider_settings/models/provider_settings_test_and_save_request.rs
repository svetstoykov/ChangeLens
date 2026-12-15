use crate::provider_settings::ProviderSettingsKey;
use serde::{Deserialize, Serialize};

/// The request to test and save one provider profile.
#[derive(Clone, Deserialize, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderSettingsTestAndSaveRequest {
    /// The revision the caller last observed, or `None` for first setup.
    pub expected_revision: Option<String>,
    /// The fresh revision the caller proposes for the saved profile.
    pub proposed_revision: String,
    /// The provider identifier.
    pub provider: String,
    /// The provider connection identifier.
    pub connection: String,
    /// The selected model identifier.
    pub model: String,
    /// The declared context-window size in tokens.
    pub context_window_tokens: i32,
    /// The declared maximum output-token count.
    pub max_output_tokens: i32,
    /// The optional declared input-token limit.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub input_limit_tokens: Option<i32>,
    /// The optional local provider port.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub port: Option<i32>,
    /// The requested API-key handling, or `None` for a local connection.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub key: Option<ProviderSettingsKey>,
}
