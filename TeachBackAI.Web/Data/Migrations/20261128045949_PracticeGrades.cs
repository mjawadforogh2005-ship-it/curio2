using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeachBackAI.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PracticeGrades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PracticePercent",
                table: "Assessment",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PracticePercent",
                table: "Assessment");
        }
    }
}
