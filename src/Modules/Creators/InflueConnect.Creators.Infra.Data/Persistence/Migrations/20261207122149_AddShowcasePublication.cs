using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcasePublication : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "first_published_at",
            schema: "creators",
            table: "showcases",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "published_at",
            schema: "creators",
            table: "showcases",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "first_published_at",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "published_at",
            schema: "creators",
            table: "showcases");
    }
}
