using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeachBackAI.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlexPersona : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Persona",
                table: "Sessions",
                type: "TEXT",
                nullable: false,
                defaultValue: "Classmate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Persona",
                table: "Sessions");
        }
    }
}
