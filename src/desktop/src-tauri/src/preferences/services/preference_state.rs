use crate::preferences::ColorThemePreferenceService;
use std::sync::Arc;

/// Stores the preference service shared by Tauri commands.
pub struct PreferenceState(Arc<dyn ColorThemePreferenceService>);

impl PreferenceState {
    /// Creates preference command state backed by `service`.
    pub fn new(service: Arc<dyn ColorThemePreferenceService>) -> Self {
        Self(service)
    }

    /// Returns the configured preference service.
    pub(crate) fn service(&self) -> Arc<dyn ColorThemePreferenceService> {
        Arc::clone(&self.0)
    }
}
