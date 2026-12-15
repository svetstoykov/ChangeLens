use crate::provider_settings::ProviderProfileSummary;
use serde::{Deserialize, Serialize};

/// The saved provider settings state.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(
    tag = "state",
    rename_all = "camelCase",
    rename_all_fields = "camelCase"
)]
pub enum ProviderSettingsGetResult {
    /// No provider profile is stored.
    Absent,
    /// A provider profile is stored.
    Configured {
        /// The key-free profile summary.
        profile: ProviderProfileSummary,
    },
    /// A provider profile file exists but cannot be read.
    Unreadable {
        /// The SHA-256 hex digest accepted as the expected revision for replacing or removing the file.
        recovery_revision: String,
    },
}
