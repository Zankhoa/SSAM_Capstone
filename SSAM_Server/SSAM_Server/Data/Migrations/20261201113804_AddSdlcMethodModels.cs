using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SSAM_Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSdlcMethodModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_Sdlc",
                table: "Projects");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_Sdlc",
                table: "Projects",
                sql: "[sdlc_method] IN ('WATERFALL', 'SCRUM', 'KANBAN', 'ITERATIVE', 'V_MODEL', 'SPIRAL', 'RAD', 'CUSTOM')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Projects_Sdlc",
                table: "Projects");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Projects_Sdlc",
                table: "Projects",
                sql: "[sdlc_method] IN ('SCRUM', 'KANBAN', 'CUSTOM')");
        }
    }
}
