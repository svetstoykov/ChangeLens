//! Shared helpers for the desktop integration test binaries.
//!
//! Each `[[test]]` binary includes this module with `#[path = "../support/mod.rs"] mod support;`, so a binary
//! uses only some of these items.
#![allow(dead_code)]

use changelens_desktop_lib::comparisons::{
    ComparisonFreshness, ComparisonRefreshRemoteBaselineResult, ComparisonRemoteBaseline,
    ComparisonService, ComparisonTargetPage, PreparedComparison,
};
use changelens_desktop_lib::editor_links::EditorLinkOpener;
use changelens_desktop_lib::engine_protocol::{EngineActionError, EngineClient};
use changelens_desktop_lib::engine_status::EngineStatusService;
use changelens_desktop_lib::repositories::{
    RepositoryFolderPicker, RepositoryHistory, RepositoryOpenResult, RepositoryRestoreResult,
    RepositoryService,
};
use raw_window_handle::HasWindowHandle;
use std::fs::{self, File};
use std::path::{Path, PathBuf};
use std::process::Command;
use std::sync::OnceLock;
use std::time::{SystemTime, UNIX_EPOCH};

/// Returns a client that runs the scripted engine protocol fixture with `arguments`, building it once.
pub fn fixture_engine_client(arguments: Vec<String>) -> EngineClient {
    static FIXTURE_BUILD: OnceLock<()> = OnceLock::new();
    FIXTURE_BUILD.get_or_init(|| build_dotnet_project(&fixture_project_path()));
    EngineClient::with_engine_path_and_arguments(fixture_dll_path(), arguments)
}

/// Returns the path of the built scripted engine protocol fixture.
pub fn fixture_dll_path() -> PathBuf {
    fixture_project_path()
        .parent()
        .expect("the fixture project must have a parent directory")
        .join("bin/Debug/net10.0/ChangeLens.EngineProtocolFixture.dll")
}

/// Returns the path of the real engine project.
pub fn engine_project_path() -> PathBuf {
    Path::new(env!("CARGO_MANIFEST_DIR"))
        .join("../../engine/ChangeLens.Engine/ChangeLens.Engine.csproj")
}

/// Returns the path of the built real engine.
pub fn engine_dll_path() -> PathBuf {
    engine_project_path()
        .parent()
        .expect("the Engine project must have a parent directory")
        .join("bin/Debug/net10.0/ChangeLens.Engine.dll")
}

/// Builds a .NET project in Debug while holding a lock shared by every test binary, so parallel
/// binaries never build into the same output directory at once.
pub fn build_dotnet_project(project: &Path) {
    let lock = File::create(Path::new(env!("CARGO_TARGET_TMPDIR")).join("dotnet-build.lock"))
        .expect("the dotnet build lock file should be creatable");
    lock.lock()
        .expect("the dotnet build lock should be acquirable");

    let build_status = Command::new("dotnet")
        .arg("build")
        .arg(project)
        .arg("--nologo")
        .status()
        .expect("the dotnet CLI should build the requested project");

    assert!(
        build_status.success(),
        "the dotnet project build should pass"
    );
}

fn fixture_project_path() -> PathBuf {
    Path::new(env!("CARGO_MANIFEST_DIR")).join(
        "../../../tests/integration/desktop/Fixtures/ChangeLens.EngineProtocolFixture/ChangeLens.EngineProtocolFixture.csproj",
    )
}

/// Owns a unique temporary path and removes whatever file or directory exists there when dropped.
pub struct TemporaryPath(PathBuf);

impl TemporaryPath {
    /// Reserves a unique temporary path whose name contains `name`.
    pub fn new(name: &str) -> Self {
        let unique_value = SystemTime::now()
            .duration_since(UNIX_EPOCH)
            .expect("the system clock must be after the Unix epoch")
            .as_nanos();

        Self(std::env::temp_dir().join(format!(
            "changelens-{name}-{}-{unique_value}",
            std::process::id()
        )))
    }

    /// Returns the reserved path.
    pub fn path(&self) -> &Path {
        &self.0
    }
}

impl Drop for TemporaryPath {
    fn drop(&mut self) {
        if self.0.is_dir() {
            let _ = fs::remove_dir_all(&self.0);
        } else {
            let _ = fs::remove_file(&self.0);
        }
    }
}

/// An engine status service that always reports ready.
pub struct SuccessfulEngineStatusService;

impl EngineStatusService for SuccessfulEngineStatusService {
    fn check_status(&self) -> Result<(), EngineActionError> {
        Ok(())
    }
}

/// An engine status service for tests that never check engine status.
pub struct UnusedEngineStatusService;

impl EngineStatusService for UnusedEngineStatusService {
    fn check_status(&self) -> Result<(), EngineActionError> {
        unreachable!("this desktop test does not check engine status")
    }
}

/// A folder picker for tests that never open one.
pub struct UnusedRepositoryFolderPicker;

impl RepositoryFolderPicker for UnusedRepositoryFolderPicker {
    fn select_folder(
        &self,
        _owner: &dyn HasWindowHandle,
    ) -> Result<Option<PathBuf>, EngineActionError> {
        unreachable!("this desktop test does not open a folder picker")
    }
}

/// An editor-link opener for tests that never open an external editor.
pub struct UnusedEditorLinkOpener;

impl EditorLinkOpener for UnusedEditorLinkOpener {
    fn open_url(&self, _url: &str) -> Result<(), EngineActionError> {
        unreachable!("this desktop test does not open editor links")
    }
}

/// A repository service for tests that never use repository actions.
pub struct UnusedRepositoryService;

impl RepositoryService for UnusedRepositoryService {
    fn open_repository_record(
        &self,
        _path: &str,
    ) -> Result<RepositoryOpenResult, EngineActionError> {
        unreachable!("this desktop test does not open repositories")
    }

    fn restore_last_repository(&self) -> Result<RepositoryRestoreResult, EngineActionError> {
        unreachable!("this desktop test does not restore repositories")
    }

    fn list_recent_repositories(&self) -> Result<RepositoryHistory, EngineActionError> {
        unreachable!("this desktop test does not list repositories")
    }

    fn remove_recent_repository(&self, _repository_id: &str) -> Result<(), EngineActionError> {
        unreachable!("this desktop test does not remove repositories")
    }
}

/// A comparison service for tests that never use comparison actions.
pub struct UnusedComparisonService;

impl ComparisonService for UnusedComparisonService {
    fn list_targets(
        &self,
        _path: &str,
        _query: Option<&str>,
        _after: Option<&str>,
        _target_set_token: Option<&str>,
    ) -> Result<ComparisonTargetPage, EngineActionError> {
        unreachable!("this desktop test does not list comparison targets")
    }

    fn prepare(
        &self,
        _path: &str,
        _target: &str,
        _source: Option<&str>,
    ) -> Result<PreparedComparison, EngineActionError> {
        unreachable!("this desktop test does not prepare comparisons")
    }

    fn check_freshness(
        &self,
        _path: &str,
        _target: &str,
        _source: Option<&str>,
        _freshness_token: &str,
    ) -> Result<ComparisonFreshness, EngineActionError> {
        unreachable!("this desktop test does not check comparison freshness")
    }

    fn check_remote_baseline(
        &self,
        _path: &str,
        _target: &str,
    ) -> Result<ComparisonRemoteBaseline, EngineActionError> {
        unreachable!("this desktop test does not check the remote baseline")
    }

    fn refresh_remote_baseline(
        &self,
        _path: &str,
        _target: &str,
    ) -> Result<ComparisonRefreshRemoteBaselineResult, EngineActionError> {
        unreachable!("this desktop test does not refresh the remote baseline")
    }
}
