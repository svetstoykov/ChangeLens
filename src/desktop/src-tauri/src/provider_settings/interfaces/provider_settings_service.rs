use crate::engine_protocol::EngineActionError;
use crate::provider_settings::{
    ProviderModelsResult, ProviderSettingsGetResult, ProviderSettingsRemovedResult,
    ProviderSettingsSavedResult, ProviderSettingsTestAndSaveRequest,
};

/// Defines provider settings actions provided by the local analysis engine.
pub trait ProviderSettingsService: Send + Sync {
    /// Reads the saved provider settings state.
    fn get_provider_settings(&self) -> Result<ProviderSettingsGetResult, EngineActionError>;

    /// Lists the bundled models for one provider.
    fn list_provider_models(
        &self,
        provider: &str,
    ) -> Result<ProviderModelsResult, EngineActionError>;

    /// Tests and saves one provider profile.
    fn test_and_save_provider(
        &self,
        request: ProviderSettingsTestAndSaveRequest,
    ) -> Result<ProviderSettingsSavedResult, EngineActionError>;

    /// Removes the saved provider profile after revision validation.
    fn remove_provider(
        &self,
        expected_revision: &str,
    ) -> Result<ProviderSettingsRemovedResult, EngineActionError>;
}
