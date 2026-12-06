using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace InflueConnect.Accounts.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddAccountRegistration : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "accounts",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_accounts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "email_deliveries",
            schema: "accounts",
            columns: table => new
            {
                event_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_email_deliveries", x => x.event_id);
            });

        migrationBuilder.CreateTable(
            name: "terms_versions",
            schema: "accounts",
            columns: table => new
            {
                version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                path = table.Column<string>(type: "text", nullable: false),
                is_current = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_terms_versions", x => x.version);
            });

        migrationBuilder.CreateTable(
            name: "identity_users",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: true),
                security_stamp = table.Column<string>(type: "text", nullable: true),
                concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                phone_number = table.Column<string>(type: "text", nullable: true),
                phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                access_failed_count = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_identity_users", x => x.id);
                table.ForeignKey(
                    name: "FK_identity_users_accounts_id",
                    column: x => x.id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "one_time_tokens",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                purpose = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                replaced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_one_time_tokens", x => x.id);
                table.ForeignKey(
                    name: "FK_one_time_tokens_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "terms_acceptances",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_terms_acceptances", x => x.id);
                table.ForeignKey(
                    name: "FK_terms_acceptances_accounts_account_id",
                    column: x => x.account_id,
                    principalSchema: "accounts",
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_terms_acceptances_terms_versions_version",
                    column: x => x.version,
                    principalSchema: "accounts",
                    principalTable: "terms_versions",
                    principalColumn: "version",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "identity_user_claims",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                claim_type = table.Column<string>(type: "text", nullable: true),
                claim_value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_identity_user_claims", x => x.id);
                table.ForeignKey(
                    name: "FK_identity_user_claims_identity_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "accounts",
                    principalTable: "identity_users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "identity_user_logins",
            schema: "accounts",
            columns: table => new
            {
                login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                provider_key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                provider_display_name = table.Column<string>(type: "text", nullable: true),
                user_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_identity_user_logins", x => new { x.login_provider, x.provider_key });
                table.ForeignKey(
                    name: "FK_identity_user_logins_identity_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "accounts",
                    principalTable: "identity_users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "identity_user_tokens",
            schema: "accounts",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_identity_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                table.ForeignKey(
                    name: "FK_identity_user_tokens_identity_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "accounts",
                    principalTable: "identity_users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            schema: "accounts",
            table: "terms_versions",
            columns: new[] { "version", "is_current", "path", "published_at" },
            values: new object[] { "2026-12-01", true, "/termos/2026-12-01", new DateTimeOffset(new DateTime(2026, 12, 1, 12, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

        migrationBuilder.CreateIndex(
            name: "IX_accounts_email",
            schema: "accounts",
            table: "accounts",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_claims_user_id",
            schema: "accounts",
            table: "identity_user_claims",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "IX_identity_user_logins_user_id",
            schema: "accounts",
            table: "identity_user_logins",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_identity_users_normalized_email",
            schema: "accounts",
            table: "identity_users",
            column: "normalized_email");

        migrationBuilder.CreateIndex(
            name: "ix_identity_users_normalized_user_name",
            schema: "accounts",
            table: "identity_users",
            column: "normalized_user_name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_one_time_tokens_account_id_purpose",
            schema: "accounts",
            table: "one_time_tokens",
            columns: new[] { "account_id", "purpose" },
            unique: true,
            filter: "used_at IS NULL AND replaced_at IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_one_time_tokens_purpose_hash",
            schema: "accounts",
            table: "one_time_tokens",
            columns: new[] { "purpose", "hash" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_terms_acceptances_account_id",
            schema: "accounts",
            table: "terms_acceptances",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_terms_acceptances_version",
            schema: "accounts",
            table: "terms_acceptances",
            column: "version");

        migrationBuilder.CreateIndex(
            name: "IX_terms_versions_is_current",
            schema: "accounts",
            table: "terms_versions",
            column: "is_current",
            unique: true,
            filter: "is_current");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "email_deliveries",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "identity_user_claims",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "identity_user_logins",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "identity_user_tokens",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "one_time_tokens",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "terms_acceptances",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "identity_users",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "terms_versions",
            schema: "accounts");

        migrationBuilder.DropTable(
            name: "accounts",
            schema: "accounts");
    }
}
