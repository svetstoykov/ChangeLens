use serde::{Deserialize, Serialize};

/// The state returned after a profile is removed.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum ProviderSettingsRemovedState {
    /// The profile was removed.
    Removed,
}

/// A removed provider profile.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderSettingsRemovedResult {
    /// The removed state.
    pub state: ProviderSettingsRemovedState,
}
