using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lectory.Server.Migrations
{
    /// <inheritdoc />
    public partial class _20261221224140_LinkGeneratedSubtitleTrack : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GeneratedTrackId",
                table: "whisper_lesson_results",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GeneratedTrackId",
                table: "whisper_lesson_results");
        }
    }
}
