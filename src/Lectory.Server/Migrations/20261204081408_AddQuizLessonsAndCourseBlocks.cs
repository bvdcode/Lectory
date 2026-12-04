using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lectory.Server.Migrations
{
    /// <inheritdoc />
    public partial class _20261204081408_AddQuizLessonsAndCourseBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VideoPath",
                table: "lessons",
                type: "character varying(1024)",
                maxLength: 1024,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1024)",
                oldMaxLength: 1024);

            migrationBuilder.AddColumn<Guid>(
                name: "BlockId",
                table: "lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "QuizVersion",
                table: "lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "course_blocks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_course_blocks", x => x.id);
                    table.ForeignKey(
                        name: "FK_course_blocks_courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "courses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quiz_passes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LessonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quiz_passes", x => x.id);
                    table.ForeignKey(
                        name: "FK_quiz_passes_lessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "lessons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quiz_passes_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_lessons_BlockId",
                table: "lessons",
                column: "BlockId");

            migrationBuilder.CreateIndex(
                name: "IX_course_blocks_CourseId",
                table: "course_blocks",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_quiz_passes_LessonId",
                table: "quiz_passes",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_quiz_passes_UserId_LessonId_Version",
                table: "quiz_passes",
                columns: new[] { "UserId", "LessonId", "Version" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_lessons_course_blocks_BlockId",
                table: "lessons",
                column: "BlockId",
                principalTable: "course_blocks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_lessons_course_blocks_BlockId",
                table: "lessons");

            migrationBuilder.DropTable(
                name: "course_blocks");

            migrationBuilder.DropTable(
                name: "quiz_passes");

            migrationBuilder.DropIndex(
                name: "IX_lessons_BlockId",
                table: "lessons");

            migrationBuilder.DropColumn(
                name: "BlockId",
                table: "lessons");

            migrationBuilder.DropColumn(
                name: "QuizVersion",
                table: "lessons");

            migrationBuilder.AlterColumn<string>(
                name: "VideoPath",
                table: "lessons",
                type: "character varying(1024)",
                maxLength: 1024,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(1024)",
                oldMaxLength: 1024,
                oldNullable: true);
        }
    }
}
