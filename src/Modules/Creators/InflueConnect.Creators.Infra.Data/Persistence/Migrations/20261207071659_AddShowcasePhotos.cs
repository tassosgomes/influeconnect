using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcasePhotos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "photo_key",
            schema: "creators",
            table: "showcases",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "photo_updated_at",
            schema: "creators",
            table: "showcases",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "photo_deletions",
            schema: "creators",
            columns: table => new
            {
                object_key = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_photo_deletions", x => x.object_key);
            });

        migrationBuilder.CreateTable(
            name: "photo_uploads",
            schema: "creators",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                showcase_id = table.Column<Guid>(type: "uuid", nullable: false),
                content_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                size_in_bytes = table.Column<int>(type: "integer", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_photo_uploads", x => x.id);
                table.ForeignKey(
                    name: "FK_photo_uploads_showcases_showcase_id",
                    column: x => x.showcase_id,
                    principalSchema: "creators",
                    principalTable: "showcases",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "photo_attempts",
            schema: "creators",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                upload_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_photo_attempts", x => x.id);
                table.ForeignKey(
                    name: "FK_photo_attempts_photo_uploads_upload_id",
                    column: x => x.upload_id,
                    principalSchema: "creators",
                    principalTable: "photo_uploads",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_showcases_photo_key",
            schema: "creators",
            table: "showcases",
            column: "photo_key");

        migrationBuilder.CreateIndex(
            name: "IX_photo_attempts_upload_id",
            schema: "creators",
            table: "photo_attempts",
            column: "upload_id");

        migrationBuilder.CreateIndex(
            name: "IX_photo_uploads_expires_at",
            schema: "creators",
            table: "photo_uploads",
            column: "expires_at");

        migrationBuilder.CreateIndex(
            name: "IX_photo_uploads_showcase_id",
            schema: "creators",
            table: "photo_uploads",
            column: "showcase_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "photo_attempts",
            schema: "creators");

        migrationBuilder.DropTable(
            name: "photo_deletions",
            schema: "creators");

        migrationBuilder.DropTable(
            name: "photo_uploads",
            schema: "creators");

        migrationBuilder.DropIndex(
            name: "IX_showcases_photo_key",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "photo_key",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "photo_updated_at",
            schema: "creators",
            table: "showcases");
    }
}
