use crate::engine_protocol::{EngineActionError, EngineClient};
use crate::engine_status::EngineStatusService;
use crate::engine_status::constants::{ENGINE_STATUS_ACTION, ENGINE_STATUS_RESPONSE_TIMEOUT};

impl EngineStatusService for EngineClient {
    fn check_status(&self) -> Result<(), EngineActionError> {
        self.execute_action::<(), ()>(ENGINE_STATUS_ACTION, None, ENGINE_STATUS_RESPONSE_TIMEOUT)
    }
}

#[cfg(test)]
mod request_fixture_tests {
    use crate::engine_protocol::assert_matches_request_fixture;
    use crate::engine_status::constants::ENGINE_STATUS_ACTION;

    #[test]
    fn check_status_request_matches_shared_fixture() {
        assert_matches_request_fixture(
            include_str!(concat!(
                env!("CARGO_MANIFEST_DIR"),
                "/../../../contracts/engine-protocol/v1/fixtures/engine-check-status.request.json"
            )),
            ENGINE_STATUS_ACTION,
            None::<()>,
        );
    }
}
