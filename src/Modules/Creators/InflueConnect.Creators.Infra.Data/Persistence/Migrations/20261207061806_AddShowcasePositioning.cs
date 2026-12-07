using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class AddShowcasePositioning : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "main_niche_id",
            schema: "creators",
            table: "showcases",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "municipality_code",
            schema: "creators",
            table: "showcases",
            type: "character varying(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "niches",
            schema: "creators",
            columns: table => new
            {
                id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                name = table.Column<string>(type: "text", nullable: false),
                display_order = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_niches", x => x.id);
            });

        migrationBuilder.InsertData(
            schema: "creators",
            table: "niches",
            columns: ["id", "name", "display_order", "is_active"],
            values: new object[,]
            {
                { "food", "Gastronomia", 1, true },
                { "fashion", "Moda", 2, true },
                { "beauty", "Beleza e autocuidado", 3, true },
                { "fitness", "Fitness e esportes", 4, true },
                { "wellness", "Bem-estar", 5, true },
                { "parenting", "Maternidade e família", 6, true },
                { "home-decor", "Casa e decoração", 7, true },
                { "travel", "Viagem e turismo", 8, true },
                { "entertainment", "Entretenimento e cultura pop", 9, true },
                { "music-dance", "Música e dança", 10, true },
                { "humor", "Humor", 11, true },
                { "tech-games", "Tecnologia e games", 12, true },
                { "education-career", "Educação e carreira", 13, true },
                { "finance-business", "Finanças e negócios", 14, true },
                { "pets", "Pets", 15, true },
                { "automotive", "Automotivo", 16, true },
                { "arts-crafts", "Arte e artesanato", 17, true },
                { "local-life", "Vida na cidade e dicas locais", 18, true },
            });

        migrationBuilder.CreateTable(
            name: "showcase_niches",
            schema: "creators",
            columns: table => new
            {
                niche_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                showcase_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_showcase_niches", x => new { x.showcase_id, x.niche_id });
                table.ForeignKey(
                    name: "FK_showcase_niches_niches_niche_id",
                    column: x => x.niche_id,
                    principalSchema: "creators",
                    principalTable: "niches",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_showcase_niches_showcases_showcase_id",
                    column: x => x.showcase_id,
                    principalSchema: "creators",
                    principalTable: "showcases",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_showcases_municipality_code",
            schema: "creators",
            table: "showcases",
            column: "municipality_code");

        migrationBuilder.CreateIndex(
            name: "IX_showcase_niches_niche_id",
            schema: "creators",
            table: "showcase_niches",
            column: "niche_id");

        migrationBuilder.AddForeignKey(
            name: "FK_showcases_municipalities_municipality_code",
            schema: "creators",
            table: "showcases",
            column: "municipality_code",
            principalSchema: "creators",
            principalTable: "municipalities",
            principalColumn: "code",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_showcases_municipalities_municipality_code",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropTable(
            name: "showcase_niches",
            schema: "creators");

        migrationBuilder.DropTable(
            name: "niches",
            schema: "creators");

        migrationBuilder.DropIndex(
            name: "IX_showcases_municipality_code",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "main_niche_id",
            schema: "creators",
            table: "showcases");

        migrationBuilder.DropColumn(
            name: "municipality_code",
            schema: "creators",
            table: "showcases");
    }
}
