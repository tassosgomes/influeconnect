using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcaseProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "bio",
            schema: "creators",
            table: "showcases",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "public_name",
            schema: "creators",
            table: "showcases",
            type: "text",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "bio",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "public_name",
            schema: "creators",
            table: "showcases");
    }
}
