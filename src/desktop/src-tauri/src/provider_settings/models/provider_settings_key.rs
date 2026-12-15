use serde::{Deserialize, Serialize};

/// The requested API-key handling for a provider profile save.
#[derive(Clone, Deserialize, Serialize)]
#[serde(
    tag = "mode",
    rename_all = "camelCase",
    rename_all_fields = "camelCase"
)]
pub enum ProviderSettingsKey {
    /// Keep the stored API key.
    Reuse,
    /// Replace the stored API key.
    Replace {
        /// The replacement API key.
        api_key: String,
    },
}
