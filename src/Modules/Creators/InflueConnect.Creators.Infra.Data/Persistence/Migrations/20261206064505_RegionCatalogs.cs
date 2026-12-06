using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InflueConnect.Creators.Infra.Data.Persistence.Migrations;

/// <inheritdoc />
public partial class RegionCatalogs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "states",
            schema: "creators",
            columns: table => new
            {
                code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                name = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_states", x => x.code);
            });

        migrationBuilder.CreateTable(
            name: "municipalities",
            schema: "creators",
            columns: table => new
            {
                code = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                state_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                name = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_municipalities", x => x.code);
                table.ForeignKey(
                    name: "FK_municipalities_states_state_code",
                    column: x => x.state_code,
                    principalSchema: "creators",
                    principalTable: "states",
                    principalColumn: "code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_municipalities_state_code",
            schema: "creators",
            table: "municipalities",
            column: "state_code");

        // IBGE Localidades snapshot fetched on 2026-12-06.
        // https://servicodados.ibge.gov.br/api/v1/localidades/estados
        // https://servicodados.ibge.gov.br/api/v1/localidades/municipios
        InsertSnapshot(migrationBuilder, "states", "ibge-states-v1.json", ["code", "name"]);
        InsertSnapshot(migrationBuilder, "municipalities", "ibge-municipalities-v1.json", ["code", "state_code", "name"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "municipalities",
            schema: "creators");

        migrationBuilder.DropTable(
            name: "states",
            schema: "creators");
    }

    private static void InsertSnapshot(MigrationBuilder migrationBuilder, string table, string file, string[] columns)
    {
        var resource = $"InflueConnect.Creators.Infra.Data.Persistence.Migrations.Data.{file}";
        using var stream = typeof(RegionCatalogs).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing IBGE snapshot: {resource}.");
        using var snapshot = JsonDocument.Parse(stream);
        var values = new object[snapshot.RootElement.GetArrayLength(), columns.Length];

        var rowIndex = 0;
        foreach (var row in snapshot.RootElement.EnumerateArray())
        {
            for (var columnIndex = 0; columnIndex < columns.Length; columnIndex++)
            {
                values[rowIndex, columnIndex] = row.GetProperty(columns[columnIndex]).GetString();
            }

            rowIndex++;
        }

        migrationBuilder.InsertData(schema: "creators", table: table, columns: columns, values: values);
    }
}
