using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrfOnline.Migrations
{
    /// <inheritdoc />
    public partial class AddIBCDQuestionDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "IBCDQuestions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "IBCDQuestions");
        }
    }
}
