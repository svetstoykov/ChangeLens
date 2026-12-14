use crate::provider_settings::ProviderModelOption;
use serde::{Deserialize, Serialize};

/// The bundled models for one provider.
#[derive(Clone, Debug, Deserialize, PartialEq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ProviderModelsResult {
    /// The selectable models ordered by display name.
    pub models: Vec<ProviderModelOption>,
    /// Whether the provider accepts a model identifier outside the bundled catalog.
    pub manual_entry_allowed: bool,
}
