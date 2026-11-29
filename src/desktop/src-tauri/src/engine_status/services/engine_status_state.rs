use crate::engine_status::EngineStatusService;
use std::sync::Arc;

/// Stores the engine status service shared by Tauri commands.
pub struct EngineStatusState(Arc<dyn EngineStatusService>);

impl EngineStatusState {
    /// Creates engine status command state backed by `engine_status_service`.
    pub fn new(engine_status_service: Arc<dyn EngineStatusService>) -> Self {
        Self(engine_status_service)
    }

    pub(crate) fn service(&self) -> Arc<dyn EngineStatusService> {
        Arc::clone(&self.0)
    }
}
