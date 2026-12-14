use crate::provider_settings::ProviderSettingsService;
use std::sync::Arc;

/// Stores the provider settings service shared by Tauri commands.
pub struct ProviderSettingsState(Arc<dyn ProviderSettingsService>);

impl ProviderSettingsState {
    /// Creates provider settings command state backed by `service`.
    pub fn new(service: Arc<dyn ProviderSettingsService>) -> Self {
        Self(service)
    }

    /// Returns the configured provider settings service.
    pub(crate) fn service(&self) -> Arc<dyn ProviderSettingsService> {
        Arc::clone(&self.0)
    }
}
