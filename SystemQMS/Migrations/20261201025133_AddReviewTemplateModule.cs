using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SystemQMS.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewTemplateModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActiveReviewTemplateId",
                table: "UnitConfigs",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReviewTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    UnitId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewTemplates_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "UnitId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReviewTemplateQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReviewTemplateId = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    AllowOther = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewTemplateQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewTemplateQuestions_ReviewTemplates_ReviewTemplateId",
                        column: x => x.ReviewTemplateId,
                        principalTable: "ReviewTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReviewTemplateOptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuestionId = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewTemplateOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewTemplateOptions_ReviewTemplateQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "ReviewTemplateQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UnitConfigs_ActiveReviewTemplateId",
                table: "UnitConfigs",
                column: "ActiveReviewTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewTemplateOptions_QuestionId",
                table: "ReviewTemplateOptions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewTemplateQuestions_ReviewTemplateId",
                table: "ReviewTemplateQuestions",
                column: "ReviewTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewTemplates_UnitId_Code",
                table: "ReviewTemplates",
                columns: new[] { "UnitId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_UnitConfigs_ReviewTemplates_ActiveReviewTemplateId",
                table: "UnitConfigs",
                column: "ActiveReviewTemplateId",
                principalTable: "ReviewTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UnitConfigs_ReviewTemplates_ActiveReviewTemplateId",
                table: "UnitConfigs");

            migrationBuilder.DropTable(
                name: "ReviewTemplateOptions");

            migrationBuilder.DropTable(
                name: "ReviewTemplateQuestions");

            migrationBuilder.DropTable(
                name: "ReviewTemplates");

            migrationBuilder.DropIndex(
                name: "IX_UnitConfigs_ActiveReviewTemplateId",
                table: "UnitConfigs");

            migrationBuilder.DropColumn(
                name: "ActiveReviewTemplateId",
                table: "UnitConfigs");
        }
    }
}
