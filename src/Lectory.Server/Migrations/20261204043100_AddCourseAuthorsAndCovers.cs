using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lectory.Server.Migrations
{
    /// <inheritdoc />
    public partial class _20261204043100_AddCourseAuthorsAndCovers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AuthorId",
                table: "courses",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoverVersion",
                table: "courses",
                type: "character varying(48)",
                maxLength: 48,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "course_authors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_course_authors", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_courses_AuthorId",
                table: "courses",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_course_authors_NormalizedName",
                table: "course_authors",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_courses_course_authors_AuthorId",
                table: "courses",
                column: "AuthorId",
                principalTable: "course_authors",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_courses_course_authors_AuthorId",
                table: "courses");

            migrationBuilder.DropTable(
                name: "course_authors");

            migrationBuilder.DropIndex(
                name: "IX_courses_AuthorId",
                table: "courses");

            migrationBuilder.DropColumn(
                name: "AuthorId",
                table: "courses");

            migrationBuilder.DropColumn(
                name: "CoverVersion",
                table: "courses");
        }
    }
}
