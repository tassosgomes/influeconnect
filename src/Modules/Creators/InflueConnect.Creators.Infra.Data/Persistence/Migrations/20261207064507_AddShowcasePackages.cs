using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcasePackages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "showcase_packages",
            schema: "creators",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                showcase_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "text", nullable: false),
                network = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                description = table.Column<string>(type: "text", nullable: false),
                price_in_cents = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                creation_order = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_showcase_packages", x => new { x.showcase_id, x.id });
                table.ForeignKey(
                    name: "FK_showcase_packages_showcases_showcase_id",
                    column: x => x.showcase_id,
                    principalSchema: "creators",
                    principalTable: "showcases",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "showcase_packages",
            schema: "creators");
    }
}
