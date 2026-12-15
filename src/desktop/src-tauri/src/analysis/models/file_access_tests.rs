use super::{
    AnalysisChangedFileKind, AnalysisChangedFileStatus, AnalysisFileContentResult,
    AnalysisFileContentStatus, AnalysisFileSide, AnalysisFileState, AnalysisLineRange,
    AnalysisListChangedFilesResult,
};

macro_rules! fixture {
    ($name:literal) => {
        include_str!(concat!(
            env!("CARGO_MANIFEST_DIR"),
            "/../../../contracts/engine-protocol/v1/fixtures/",
            $name
        ))
    };
}

const LIST_FIXTURE: &str = fixture!("analysis-list-changed-files.result.json");
const CONTENT_FIXTURES: [&str; 10] = [
    fixture!("analysis-get-file-content.absent.result.json"),
    fixture!("analysis-get-file-content.available-after.result.json"),
    fixture!("analysis-get-file-content.available-before.result.json"),
    fixture!("analysis-get-file-content.binary.result.json"),
    fixture!("analysis-get-file-content.exceeded-analysis-limit.result.json"),
    fixture!("analysis-get-file-content.redacted.result.json"),
    fixture!("analysis-get-file-content.too-large.result.json"),
    fixture!("analysis-get-file-content.unavailable.result.json"),
    fixture!("analysis-get-file-content.unchanged-context.result.json"),
    fixture!("analysis-get-file-content.withheld.result.json"),
];

#[test]
fn deserializes_the_changed_file_list_fixture() {
    let list: AnalysisListChangedFilesResult = result_from_fixture(LIST_FIXTURE);

    assert_eq!(list.files.len(), 6);
    assert_eq!(list.files[0].kind, AnalysisChangedFileKind::Code);
    assert_eq!(list.files[1].kind, AnalysisChangedFileKind::Test);
    assert_eq!(list.files[2].kind, AnalysisChangedFileKind::Benchmark);
    assert_eq!(list.files[3].status, AnalysisChangedFileStatus::Renamed);
    assert_eq!(
        list.files[3].previous_path.as_deref(),
        Some("src/Original.cs")
    );
    assert_eq!(list.files[3].kind, AnalysisChangedFileKind::Code);
    assert_eq!(list.files[4].status, AnalysisChangedFileStatus::TypeChanged);
    assert_eq!(list.files[4].kind, AnalysisChangedFileKind::Code);
    assert!(list.files[5].withheld);
    assert_eq!(list.files[5].kind, AnalysisChangedFileKind::Code);
}

#[test]
fn deserializes_every_file_content_fixture() {
    for fixture in CONTENT_FIXTURES {
        result_from_fixture::<AnalysisFileContentResult>(fixture);
    }
}

#[test]
fn file_content_fixtures_carry_their_documented_shapes() {
    let after: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[1]);
    let before: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[2]);
    let unchanged: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[8]);
    let exceeded: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[4]);
    let redacted: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[5]);
    let withheld: AnalysisFileContentResult = result_from_fixture(CONTENT_FIXTURES[9]);

    assert_eq!(after.side, AnalysisFileSide::After);
    assert_eq!(
        after.changed_lines,
        Some(vec![AnalysisLineRange {
            start_line: 5,
            end_line: 5
        }])
    );
    assert_eq!(before.side, AnalysisFileSide::Before);
    assert_eq!(before.changed_lines, None);
    assert_eq!(unchanged.status, AnalysisFileContentStatus::Unchanged);
    assert_eq!(unchanged.changed_lines, Some(Vec::new()));
    assert!(exceeded.exceeded_analysis_blob_limit);
    assert_eq!(redacted.redacted_line_count, 1);
    assert_eq!(withheld.state, AnalysisFileState::Withheld);
    assert_eq!(withheld.text, None);
}

#[test]
fn rejects_malformed_file_content() {
    let mutations: [fn(&mut serde_json::Value); 11] = [
        |value| value["extra"] = serde_json::json!(true),
        |value| value["state"] = serde_json::json!("unknown"),
        |value| value["status"] = serde_json::json!("copied"),
        |value| value["path"] = serde_json::json!(""),
        |value| value["path"] = serde_json::json!("a".repeat(4097)),
        |value| value["text"] = serde_json::Value::Null,
        |value| value["changedLines"] = serde_json::json!([{ "startLine": 0, "endLine": 1 }]),
        |value| value["redactedLineCount"] = serde_json::json!(-1),
        |value| {
            value["side"] = serde_json::json!("before");
            value["changedLines"] = serde_json::json!([]);
        },
        |value| value["changedLines"] = serde_json::Value::Null,
        |value| {
            value.as_object_mut().unwrap().remove("previousPath");
        },
    ];

    for mutate in mutations {
        let mut value = fixture_result(CONTENT_FIXTURES[1]);
        mutate(&mut value);

        serde_json::from_value::<AnalysisFileContentResult>(value)
            .expect_err("malformed file content must be rejected");
    }
}

#[test]
fn rejects_text_or_ranges_on_a_file_that_is_not_available() {
    let mut value = fixture_result(CONTENT_FIXTURES[3]);
    value["text"] = serde_json::json!("binary text");
    serde_json::from_value::<AnalysisFileContentResult>(value)
        .expect_err("a binary file must carry no text");

    let mut value = fixture_result(CONTENT_FIXTURES[3]);
    value["redactedLineCount"] = serde_json::json!(1);
    serde_json::from_value::<AnalysisFileContentResult>(value)
        .expect_err("a binary file must carry no redactions");
}

#[test]
fn rejects_malformed_changed_file_lists() {
    let mutations: [fn(&mut serde_json::Value); 7] = [
        |value| value["files"][0]["status"] = serde_json::json!("unchanged"),
        |value| value["files"][0]["kind"] = serde_json::json!("other"),
        |value| value["files"][0]["extra"] = serde_json::json!(1),
        |value| value["files"][0]["path"] = serde_json::json!(""),
        |value| value["extra"] = serde_json::json!(1),
        |value| {
            value["files"][0]
                .as_object_mut()
                .unwrap()
                .remove("withheld");
        },
        |value| {
            value["files"][0].as_object_mut().unwrap().remove("kind");
        },
    ];

    for mutate in mutations {
        let mut value = fixture_result(LIST_FIXTURE);
        mutate(&mut value);

        serde_json::from_value::<AnalysisListChangedFilesResult>(value)
            .expect_err("a malformed changed-file list must be rejected");
    }
}

fn result_from_fixture<T: serde::de::DeserializeOwned>(fixture: &str) -> T {
    serde_json::from_value(fixture_result(fixture))
        .expect("the canonical shared analysis fixture must deserialize")
}

fn fixture_result(fixture: &str) -> serde_json::Value {
    let envelope: serde_json::Value =
        serde_json::from_str(fixture).expect("the shared analysis fixture must be JSON");
    envelope["result"].clone()
}
