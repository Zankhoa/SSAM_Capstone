using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSAM_Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSdsDocumentSequenceScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectSequences_Scope",
                table: "ProjectSequences");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DocumentNodes_DocType",
                table: "DocumentNodes");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectSequences_Scope",
                table: "ProjectSequences",
                sql: "[scope] IN ('ISSUE','TESTCASE','REQ','DOC_BRD','DOC_SRS','DOC_SDS','DOC_ADR','DOC_UI_SPEC','DOC_TEST_PLAN','DOC_OTHER')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DocumentNodes_DocType",
                table: "DocumentNodes",
                sql: "([kind] = 'FOLDER' AND [doc_type] IS NULL) OR ([kind] = 'PAGE' AND [doc_type] IN ('URD','BRD','SRS','SDS','ADR','UI_SPEC','TEST_PLAN','OTHER'))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectSequences_Scope",
                table: "ProjectSequences");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DocumentNodes_DocType",
                table: "DocumentNodes");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectSequences_Scope",
                table: "ProjectSequences",
                sql: "[scope] IN ('ISSUE','TESTCASE','REQ','DOC_BRD','DOC_SRS','DOC_ADR','DOC_UI_SPEC','DOC_TEST_PLAN','DOC_OTHER')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DocumentNodes_DocType",
                table: "DocumentNodes",
                sql: "([kind] = 'FOLDER' AND [doc_type] IS NULL) OR ([kind] = 'PAGE' AND [doc_type] IN ('URD','BRD','SRS','ADR','UI_SPEC','TEST_PLAN','OTHER'))");
        }
    }
}
