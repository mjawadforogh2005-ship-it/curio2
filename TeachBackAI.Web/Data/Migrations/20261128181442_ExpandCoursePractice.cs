using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TeachBackAI.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandCoursePractice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PracticeCardJson",
                table: "ChatMessage",
                type: "TEXT",
                nullable: true);

            migrationBuilder.InsertData(
                table: "Topics",
                columns: new[] { "Id", "Description", "Difficulty", "ExpectedKnowledge", "FollowUp", "Objectives", "Opening", "Subject", "Title" },
                values: new object[,]
                {
                    { 4, "Model patterns, rates of change and linear equations.", "Foundations", "Signed numbers and basic arithmetic.", "How could two journeys reveal the starting fee?", "Connect algebraic expressions to quantities and solve for unknowns.", "If a taxi charges a starting fee, does doubling the distance double the fare?", "Math", "Math" },
                    { 5, "Predict motion from speed, acceleration and time.", "Foundations", "Distances, times and basic arithmetic.", "How would its position change each second?", "Distinguish speed from acceleration and track units.", "Can an object move when its acceleration is zero?", "Physics", "Physics" },
                    { 6, "Count particles, compare amounts and reason about solutions.", "Foundations", "Ratios, multiplication and division.", "How could molar mass change your prediction?", "Distinguish mass, amount of substance and concentration.", "Do equal masses of two substances always contain equal numbers of molecules?", "Chemistry", "Chemistry" }
                });

            migrationBuilder.InsertData(
                table: "Misconception",
                columns: new[] { "Id", "Correction", "Statement", "TopicId" },
                values: new object[,]
                {
                    { 4, "A nonzero intercept is added once and does not double.", "Doubling the input always doubles the output of a linear formula.", 4 },
                    { 5, "Zero acceleration means velocity stays constant, including a nonzero velocity.", "Zero acceleration means zero speed.", 5 },
                    { 6, "Amount in moles equals mass divided by molar mass; equal masses can represent different amounts.", "Equal masses of all substances contain equal numbers of molecules.", 6 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Misconception",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Misconception",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Misconception",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Topics",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Topics",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Topics",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DropColumn(
                name: "PracticeCardJson",
                table: "ChatMessage");
        }
    }
}
