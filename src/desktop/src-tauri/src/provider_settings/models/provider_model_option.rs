use serde::{Deserialize, Serialize};

/// One selectable bundled model and its declared limits.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderModelOption {
    /// The exact provider model identifier.
    pub id: String,
    /// The display name.
    pub display_name: String,
    /// The declared context-window size in tokens.
    pub context_window_tokens: i32,
    /// The declared maximum output-token count.
    pub max_output_tokens: i32,
    /// The optional declared input-token limit.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub input_limit_tokens: Option<i32>,
}
