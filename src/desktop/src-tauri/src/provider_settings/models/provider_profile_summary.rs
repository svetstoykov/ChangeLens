use serde::{Deserialize, Serialize};

/// The key-free summary of one saved provider profile.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderProfileSummary {
    /// The opaque caller-supplied profile revision.
    pub revision: String,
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
    /// Whether a provider API key is stored.
    pub key_saved: bool,
    /// The fixed provider base address.
    pub destination: String,
}
