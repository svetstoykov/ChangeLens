use crate::engine_protocol::EngineActionError;

/// Defines the engine status check used by the status command.
pub trait EngineStatusService: Send + Sync {
    /// Checks that the engine starts and answers the status action.
    fn check_status(&self) -> Result<(), EngineActionError>;
}
