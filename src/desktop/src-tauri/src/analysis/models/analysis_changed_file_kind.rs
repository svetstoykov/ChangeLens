use serde::{Deserialize, Serialize};

/// Describes whether a changed file is production code, a test, or a benchmark.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub enum AnalysisChangedFileKind {
    Code,
    Test,
    Benchmark,
}
