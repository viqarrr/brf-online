using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrfOnline.Migrations
{
    /// <inheritdoc />
    public partial class AddIBCDQuestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IBCDQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FormTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Label = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IBCDQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IBCDQuestions_IBCDQuestions_ParentQuestionId",
                        column: x => x.ParentQuestionId,
                        principalTable: "IBCDQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IBCDQuestionOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IBCDQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IBCDQuestionOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IBCDQuestionOptions_IBCDQuestions_IBCDQuestionId",
                        column: x => x.IBCDQuestionId,
                        principalTable: "IBCDQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IBCDAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FormResponseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IBCDQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TextValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SelectedOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IBCDAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IBCDAnswers_IBCDQuestionOptions_SelectedOptionId",
                        column: x => x.SelectedOptionId,
                        principalTable: "IBCDQuestionOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IBCDAnswers_IBCDQuestions_IBCDQuestionId",
                        column: x => x.IBCDQuestionId,
                        principalTable: "IBCDQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IBCDAnswers_FormResponseId_IBCDQuestionId",
                table: "IBCDAnswers",
                columns: new[] { "FormResponseId", "IBCDQuestionId" });

            migrationBuilder.CreateIndex(
                name: "IX_IBCDAnswers_IBCDQuestionId",
                table: "IBCDAnswers",
                column: "IBCDQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_IBCDAnswers_SelectedOptionId",
                table: "IBCDAnswers",
                column: "SelectedOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_IBCDQuestionOptions_IBCDQuestionId_OrderIndex",
                table: "IBCDQuestionOptions",
                columns: new[] { "IBCDQuestionId", "OrderIndex" });

            migrationBuilder.CreateIndex(
                name: "IX_IBCDQuestions_FormTemplateId_ParentQuestionId_OrderIndex",
                table: "IBCDQuestions",
                columns: new[] { "FormTemplateId", "ParentQuestionId", "OrderIndex" });

            migrationBuilder.CreateIndex(
                name: "IX_IBCDQuestions_ParentQuestionId",
                table: "IBCDQuestions",
                column: "ParentQuestionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IBCDAnswers");

            migrationBuilder.DropTable(
                name: "IBCDQuestionOptions");

            migrationBuilder.DropTable(
                name: "IBCDQuestions");
        }
    }
}
