use crate::provider_settings::ProviderProfileSummary;
use serde::{Deserialize, Serialize};

/// The state returned after a profile is saved.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ProviderSettingsSavedState {
    /// The profile was saved.
    Saved,
}

/// A successfully saved provider profile.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderSettingsSavedResult {
    /// The saved state.
    pub state: ProviderSettingsSavedState,
    /// The key-free saved profile summary.
    pub profile: ProviderProfileSummary,
}
