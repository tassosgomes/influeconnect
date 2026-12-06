using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Accounts.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddAdminMfa : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "is_operational",
            schema: "accounts",
            table: "terms_acceptances",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "enrollment_started",
            schema: "accounts",
            table: "mfa_challenges",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "is_operational",
            schema: "accounts",
            table: "terms_acceptances");

        migrationBuilder.DropColumn(
            name: "enrollment_started",
            schema: "accounts",
            table: "mfa_challenges");
    }
}
