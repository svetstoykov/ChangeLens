use serde::{Deserialize, Serialize};

/// Identifies the test framework detected for a linked test file.
#[derive(Clone, Copy, Debug, Deserialize, PartialEq, Eq, Serialize)]
pub enum ReadingTestFramework {
    #[serde(rename = "xUnit")]
    XUnit,
    #[serde(rename = "NUnit")]
    NUnit,
    #[serde(rename = "MSTest")]
    MSTest,
    #[serde(rename = "Vitest")]
    Vitest,
    #[serde(rename = "Jest")]
    Jest,
    #[serde(rename = "Playwright")]
    Playwright,
    #[serde(rename = "Mocha")]
    Mocha,
    #[serde(rename = "pytest")]
    Pytest,
    #[serde(rename = "unittest")]
    Unittest,
    #[serde(rename = "go test")]
    GoTest,
    #[serde(rename = "built-in")]
    BuiltIn,
    #[serde(rename = "JUnit")]
    JUnit,
    #[serde(rename = "TestNG")]
    TestNG,
    #[serde(rename = "Kotest")]
    Kotest,
    #[serde(rename = "GoogleTest")]
    GoogleTest,
    #[serde(rename = "Catch2")]
    Catch2,
    #[serde(rename = "Unity")]
    Unity,
    #[serde(rename = "Check")]
    Check,
    #[serde(rename = "PHPUnit")]
    PHPUnit,
    #[serde(rename = "Pest")]
    Pest,
    #[serde(rename = "RSpec")]
    RSpec,
    #[serde(rename = "Minitest")]
    Minitest,
    #[serde(rename = "ScalaTest")]
    ScalaTest,
    #[serde(rename = "MUnit")]
    MUnit,
    #[serde(rename = "Bats")]
    Bats,
    #[serde(rename = "Pester")]
    Pester,
    #[serde(rename = "Expecto")]
    Expecto,
}
