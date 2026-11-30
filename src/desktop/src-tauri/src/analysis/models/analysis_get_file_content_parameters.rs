use crate::analysis::models::AnalysisFileSide;
use serde::Serialize;

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
pub(crate) struct AnalysisGetFileContentParameters<'a> {
    pub(crate) run_id: &'a str,
    pub(crate) path: &'a str,
    pub(crate) side: AnalysisFileSide,
}
