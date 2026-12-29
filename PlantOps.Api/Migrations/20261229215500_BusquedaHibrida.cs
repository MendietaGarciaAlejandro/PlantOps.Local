using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlantOps.Api.Datos;

#nullable disable

namespace PlantOps.Api.Migrations;

[DbContext(typeof(PlantOpsContexto))]
[Migration("20261229215500_BusquedaHibrida")]
public partial class BusquedaHibrida : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE INDEX "IX_fragmentos_documento_contenido_fts"
            ON fragmentos_documento
            USING GIN (to_tsvector('spanish', "Contenido"));
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """DROP INDEX "IX_fragmentos_documento_contenido_fts";""");
    }
}
