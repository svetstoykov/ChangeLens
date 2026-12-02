export function TestsTab() {
  return (
    <div className="tests-tab">
      <p className="unknown-state">
        Tests: <em>Unknown — not analyzed</em>
      </p>
      <p className="tests-tab-note">
        ChangeLens does not find, run, or report tests yet.
      </p>
    </div>
  );
}
