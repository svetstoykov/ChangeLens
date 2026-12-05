using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeLens.Infrastructure.LocalState.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStructuralAnalysisEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_analysis_runs_active_repository",
                table: "analysis_runs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_analysis_runs_state",
                table: "analysis_runs");

            migrationBuilder.AddColumn<int>(
                name: "changed_symbol_count",
                table: "analysis_runs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "changed_symbol_detail",
                table: "analysis_runs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "detected_stack_count",
                table: "analysis_runs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "detected_stack_detail",
                table: "analysis_runs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "related_test_count",
                table: "analysis_runs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "related_test_detail",
                table: "analysis_runs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_analysis_runs_active_repository",
                table: "analysis_runs",
                column: "canonical_repository_path_key",
                unique: true,
                filter: "state IN ('pendingCapture','capturing','understandingRepository','collectingEvidence','connectingEvidence','assemblingStory','validatingAndPublishing','discovering','collecting','persisting')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_analysis_runs_state",
                table: "analysis_runs",
                sql: "state IN ('pendingCapture','capturing','understandingRepository','collectingEvidence','connectingEvidence','assemblingStory','validatingAndPublishing','completed','completedWithLimitations','cancelled','failed','interrupted','discovering','collecting','persisting')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_analysis_runs_structural_counts",
                table: "analysis_runs",
                sql: "(detected_stack_count IS NULL OR detected_stack_count >= 0) AND (changed_symbol_count IS NULL OR changed_symbol_count >= 0) AND (related_test_count IS NULL OR related_test_count >= 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_analysis_runs_active_repository",
                table: "analysis_runs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_analysis_runs_state",
                table: "analysis_runs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_analysis_runs_structural_counts",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "changed_symbol_count",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "changed_symbol_detail",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "detected_stack_count",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "detected_stack_detail",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "related_test_count",
                table: "analysis_runs");

            migrationBuilder.DropColumn(
                name: "related_test_detail",
                table: "analysis_runs");

            migrationBuilder.CreateIndex(
                name: "IX_analysis_runs_active_repository",
                table: "analysis_runs",
                column: "canonical_repository_path_key",
                unique: true,
                filter: "state IN ('pendingCapture','capturing','discovering','collecting','persisting')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_analysis_runs_state",
                table: "analysis_runs",
                sql: "state IN ('pendingCapture','capturing','discovering','collecting','persisting','completed','completedWithLimitations','cancelled','failed','interrupted')");
        }
    }
}
