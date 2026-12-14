use std::time::Duration;

pub(crate) const PROVIDER_SETTINGS_GET_ACTION: &str = "providerSettings.get";
pub(crate) const PROVIDER_SETTINGS_MODELS_ACTION: &str = "providerSettings.models";
pub(crate) const PROVIDER_SETTINGS_TEST_AND_SAVE_ACTION: &str = "providerSettings.testAndSave";
pub(crate) const PROVIDER_SETTINGS_REMOVE_ACTION: &str = "providerSettings.remove";
pub(crate) const PROVIDER_SETTINGS_RESPONSE_TIMEOUT: Duration = Duration::from_secs(5);
pub(crate) const PROVIDER_SETTINGS_TEST_AND_SAVE_RESPONSE_TIMEOUT: Duration =
    Duration::from_secs(45);
