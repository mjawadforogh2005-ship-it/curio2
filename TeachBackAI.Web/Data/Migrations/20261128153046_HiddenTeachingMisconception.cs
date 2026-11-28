using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeachBackAI.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HiddenTeachingMisconception : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HiddenMisconceptionId",
                table: "Sessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_HiddenMisconceptionId",
                table: "Sessions",
                column: "HiddenMisconceptionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_Misconception_HiddenMisconceptionId",
                table: "Sessions",
                column: "HiddenMisconceptionId",
                principalTable: "Misconception",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_Misconception_HiddenMisconceptionId",
                table: "Sessions");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_HiddenMisconceptionId",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "HiddenMisconceptionId",
                table: "Sessions");
        }
    }
}
