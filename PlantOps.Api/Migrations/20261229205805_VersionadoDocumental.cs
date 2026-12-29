using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlantOps.Api.Migrations
{
    /// <inheritdoc />
    public partial class VersionadoDocumental : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsVersionActual",
                table: "documentos_mantenimiento",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "NumeroVersion",
                table: "documentos_mantenimiento",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                """
                WITH versiones AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (
                               PARTITION BY "ArrendatarioId", "PlantaId", "NombreArchivo"
                               ORDER BY "FechaCreacion", "Id") AS numero_version,
                           ROW_NUMBER() OVER (
                               PARTITION BY "ArrendatarioId", "PlantaId", "NombreArchivo"
                               ORDER BY
                                   CASE WHEN "Estado" = 'Indexado' THEN 0 ELSE 1 END,
                                   "FechaCreacion" DESC,
                                   "Id" DESC) AS numero_actual,
                           BOOL_OR("Estado" = 'Indexado') OVER (
                               PARTITION BY "ArrendatarioId", "PlantaId", "NombreArchivo") AS tiene_indexado
                    FROM documentos_mantenimiento
                )
                UPDATE documentos_mantenimiento AS documento
                SET "NumeroVersion" = versiones.numero_version::integer,
                    "EsVersionActual" = versiones.numero_actual = 1 AND versiones.tiene_indexado
                FROM versiones
                WHERE documento."Id" = versiones."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_documentos_mantenimiento_version",
                table: "documentos_mantenimiento",
                columns: new[] { "ArrendatarioId", "PlantaId", "NombreArchivo", "NumeroVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_documentos_mantenimiento_version_actual",
                table: "documentos_mantenimiento",
                columns: new[] { "ArrendatarioId", "PlantaId", "NombreArchivo" },
                filter: "\"EsVersionActual\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_documentos_mantenimiento_version",
                table: "documentos_mantenimiento");

            migrationBuilder.DropIndex(
                name: "IX_documentos_mantenimiento_version_actual",
                table: "documentos_mantenimiento");

            migrationBuilder.DropColumn(
                name: "EsVersionActual",
                table: "documentos_mantenimiento");

            migrationBuilder.DropColumn(
                name: "NumeroVersion",
                table: "documentos_mantenimiento");
        }
    }
}
