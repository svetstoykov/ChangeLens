use crate::engine_protocol::{EngineActionError, EngineClient};
use crate::provider_settings::constants::{
    PROVIDER_SETTINGS_GET_ACTION, PROVIDER_SETTINGS_MODELS_ACTION, PROVIDER_SETTINGS_REMOVE_ACTION,
    PROVIDER_SETTINGS_RESPONSE_TIMEOUT, PROVIDER_SETTINGS_TEST_AND_SAVE_ACTION,
    PROVIDER_SETTINGS_TEST_AND_SAVE_RESPONSE_TIMEOUT,
};
use crate::provider_settings::models::{
    ProviderSettingsModelsParameters, ProviderSettingsRemoveParameters,
};
use crate::provider_settings::{
    ProviderModelsResult, ProviderSettingsGetResult, ProviderSettingsRemovedResult,
    ProviderSettingsSavedResult, ProviderSettingsService, ProviderSettingsTestAndSaveRequest,
};

impl ProviderSettingsService for EngineClient {
    fn get_provider_settings(&self) -> Result<ProviderSettingsGetResult, EngineActionError> {
        self.execute_action::<Option<()>, ProviderSettingsGetResult>(
            PROVIDER_SETTINGS_GET_ACTION,
            None,
            PROVIDER_SETTINGS_RESPONSE_TIMEOUT,
        )
    }

    fn list_provider_models(
        &self,
        provider: &str,
    ) -> Result<ProviderModelsResult, EngineActionError> {
        self.execute_action(
            PROVIDER_SETTINGS_MODELS_ACTION,
            Some(ProviderSettingsModelsParameters { provider }),
            PROVIDER_SETTINGS_RESPONSE_TIMEOUT,
        )
    }

    fn test_and_save_provider(
        &self,
        request: ProviderSettingsTestAndSaveRequest,
    ) -> Result<ProviderSettingsSavedResult, EngineActionError> {
        self.execute_action(
            PROVIDER_SETTINGS_TEST_AND_SAVE_ACTION,
            Some(request),
            PROVIDER_SETTINGS_TEST_AND_SAVE_RESPONSE_TIMEOUT,
        )
    }

    fn remove_provider(
        &self,
        expected_revision: &str,
    ) -> Result<ProviderSettingsRemovedResult, EngineActionError> {
        self.execute_action(
            PROVIDER_SETTINGS_REMOVE_ACTION,
            Some(ProviderSettingsRemoveParameters { expected_revision }),
            PROVIDER_SETTINGS_RESPONSE_TIMEOUT,
        )
    }
}
