using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace InflueConnect.Accounts.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddAdminAccountActions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "session_version",
            schema: "accounts",
            table: "accounts",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "admin_actions",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                performed_by = table.Column<Guid>(type: "uuid", nullable: false),
                performed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                sequence = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_admin_actions", x => x.id);
                table.ForeignKey(
                    name: "FK_admin_actions_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_admin_actions_account_id_performed_at_sequence",
            schema: "accounts",
            table: "admin_actions",
            columns: new[] { "account_id", "performed_at", "sequence" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "admin_actions",
            schema: "accounts");

        migrationBuilder.DropColumn(
            name: "session_version",
            schema: "accounts",
            table: "accounts");
    }
}
