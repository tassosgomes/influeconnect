using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Accounts.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AdvertiserProfiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "advertiser_segment_id",
            schema: "accounts",
            table: "accounts",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "target_region_municipality_code",
            schema: "accounts",
            table: "accounts",
            type: "character varying(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "target_region_scope",
            schema: "accounts",
            table: "accounts",
            type: "character varying(12)",
            maxLength: 12,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "target_region_state_code",
            schema: "accounts",
            table: "accounts",
            type: "character varying(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "advertiser_segments",
            schema: "accounts",
            columns: table => new
            {
                id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_advertiser_segments", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_accounts_advertiser_segment_id",
            schema: "accounts",
            table: "accounts",
            column: "advertiser_segment_id");

        migrationBuilder.AddForeignKey(
            name: "FK_accounts_advertiser_segments_advertiser_segment_id",
            schema: "accounts",
            table: "accounts",
            column: "advertiser_segment_id",
            principalSchema: "accounts",
            principalTable: "advertiser_segments",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.InsertData(
            schema: "accounts",
            table: "advertiser_segments",
            columns: ["id", "name", "is_active"],
            values: new object[,]
            {
                { "food-restaurants", "Restaurantes, bares sem foco em bebida alcoólica e lanchonetes", true },
                { "food-bakery", "Padarias e confeitarias", true },
                { "food-grocery", "Mercados, hortifruti e empórios", true },
                { "fashion-apparel", "Moda e vestuário", true },
                { "fashion-shoes-accessories", "Calçados e acessórios", true },
                { "kids", "Moda e produtos infantis", true },
                { "beauty-noninvasive", "Beleza e estética não invasiva (salões, barbearias, cosméticos)", true },
                { "fitness", "Academias e esportes", true },
                { "wellness", "Bem-estar sem alegação terapêutica (yoga, pilates, massagem relaxante)", true },
                { "home-decor", "Casa e decoração", true },
                { "construction", "Construção e reforma", true },
                { "pets", "Pet shops e serviços para pets", true },
                { "education", "Educação e cursos", true },
                { "tech-electronics", "Tecnologia e eletrônicos", true },
                { "automotive", "Serviços e produtos automotivos", true },
                { "tourism", "Turismo e hospedagem", true },
                { "events-entertainment", "Eventos e entretenimento", true },
                { "professional-services", "Serviços profissionais", true },
                { "gifts-stationery", "Presentes e papelaria", true },
                { "real-estate", "Imóveis", true },
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_accounts_advertiser_segments_advertiser_segment_id",
            schema: "accounts",
            table: "accounts");

        migrationBuilder.DropTable(
            name: "advertiser_segments",
            schema: "accounts");

        migrationBuilder.DropIndex(
            name: "IX_accounts_advertiser_segment_id",
            schema: "accounts",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "advertiser_segment_id",
            schema: "accounts",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "target_region_municipality_code",
            schema: "accounts",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "target_region_scope",
            schema: "accounts",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "target_region_state_code",
            schema: "accounts",
            table: "accounts");
    }
}
