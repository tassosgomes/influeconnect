using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcaseNetworks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "showcase_networks",
            schema: "creators",
            columns: table => new
            {
                network = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                showcase_id = table.Column<Guid>(type: "uuid", nullable: false),
                handle = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                declared_followers = table.Column<int>(type: "integer", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_showcase_networks", x => new { x.showcase_id, x.network });
                table.ForeignKey(
                    name: "FK_showcase_networks_showcases_showcase_id",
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
            name: "showcase_networks",
            schema: "creators");
    }
}
