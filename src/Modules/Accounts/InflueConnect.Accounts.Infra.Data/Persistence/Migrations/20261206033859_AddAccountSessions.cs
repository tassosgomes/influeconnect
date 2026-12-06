using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Accounts.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddAccountSessions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "created_at",
            schema: "accounts",
            table: "accounts",
            type: "timestamp with time zone",
            nullable: true);

        // Registration recorded the account creation time as its first terms acceptance.
        migrationBuilder.Sql("""
            UPDATE accounts.accounts AS account
            SET created_at = COALESCE(
                (SELECT MIN(accepted_at) FROM accounts.terms_acceptances WHERE account_id = account.id),
                uuid_extract_timestamp(account.id));
            """);

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "created_at",
            schema: "accounts",
            table: "accounts",
            type: "timestamp with time zone",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "timestamp with time zone",
            oldNullable: true);

        migrationBuilder.CreateTable(
            name: "mfa_challenges",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                attempts = table.Column<int>(type: "integer", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_mfa_challenges", x => x.id);
                table.ForeignKey(
                    name: "FK_mfa_challenges_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "refresh_tokens",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                family_id = table.Column<Guid>(type: "uuid", nullable: false),
                hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_refresh_tokens", x => x.id);
                table.ForeignKey(
                    name: "FK_refresh_tokens_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_mfa_challenges_account_id",
            schema: "accounts",
            table: "mfa_challenges",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_mfa_challenges_hash",
            schema: "accounts",
            table: "mfa_challenges",
            column: "hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_refresh_tokens_account_id",
            schema: "accounts",
            table: "refresh_tokens",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_tokens_family_id",
            schema: "accounts",
            table: "refresh_tokens",
            column: "family_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_tokens_hash",
            schema: "accounts",
            table: "refresh_tokens",
            column: "hash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "mfa_challenges",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "refresh_tokens",
            schema: "accounts");

        migrationBuilder.DropColumn(
            name: "created_at",
            schema: "accounts",
            table: "accounts");
    }
}
