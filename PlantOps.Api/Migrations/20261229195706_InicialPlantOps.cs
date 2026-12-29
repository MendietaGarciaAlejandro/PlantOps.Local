using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace PlantOps.Api.Migrations
{
    /// <inheritdoc />
    public partial class InicialPlantOps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "arrendatarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_arrendatarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "plantas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArrendatarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plantas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_plantas_arrendatarios_ArrendatarioId",
                        column: x => x.ArrendatarioId,
                        principalTable: "arrendatarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "activos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArrendatarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TipoActivo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_activos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_activos_plantas_PlantaId",
                        column: x => x.PlantaId,
                        principalTable: "plantas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "conversaciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArrendatarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantaId = table.Column<Guid>(type: "uuid", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_conversaciones_plantas_PlantaId",
                        column: x => x.PlantaId,
                        principalTable: "plantas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "documentos_mantenimiento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArrendatarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    NombreArchivo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MotivoFallo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documentos_mantenimiento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documentos_mantenimiento_plantas_PlantaId",
                        column: x => x.PlantaId,
                        principalTable: "plantas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mensajes_conversacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mensajes_conversacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_mensajes_conversacion_conversaciones_ConversacionId",
                        column: x => x.ConversacionId,
                        principalTable: "conversaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fragmentos_documento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ArrendatarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlantaId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroPagina = table.Column<int>(type: "integer", nullable: false),
                    IndiceFragmento = table.Column<int>(type: "integer", nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    Embedding = table.Column<Vector>(type: "vector(768)", nullable: false),
                    ModeloEmbedding = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fragmentos_documento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_fragmentos_documento_documentos_mantenimiento_DocumentoId",
                        column: x => x.DocumentoId,
                        principalTable: "documentos_mantenimiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "trazas_recuperacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MensajeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FragmentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Distancia = table.Column<double>(type: "double precision", nullable: false),
                    Posicion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trazas_recuperacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_trazas_recuperacion_fragmentos_documento_FragmentoId",
                        column: x => x.FragmentoId,
                        principalTable: "fragmentos_documento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_trazas_recuperacion_mensajes_conversacion_MensajeId",
                        column: x => x.MensajeId,
                        principalTable: "mensajes_conversacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_activos_ArrendatarioId_PlantaId_Codigo",
                table: "activos",
                columns: new[] { "ArrendatarioId", "PlantaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_activos_PlantaId",
                table: "activos",
                column: "PlantaId");

            migrationBuilder.CreateIndex(
                name: "IX_conversaciones_PlantaId",
                table: "conversaciones",
                column: "PlantaId");

            migrationBuilder.CreateIndex(
                name: "IX_documentos_mantenimiento_ArrendatarioId_PlantaId_Sha256",
                table: "documentos_mantenimiento",
                columns: new[] { "ArrendatarioId", "PlantaId", "Sha256" });

            migrationBuilder.CreateIndex(
                name: "IX_documentos_mantenimiento_PlantaId",
                table: "documentos_mantenimiento",
                column: "PlantaId");

            migrationBuilder.CreateIndex(
                name: "IX_fragmentos_documento_ArrendatarioId_PlantaId_DocumentoId",
                table: "fragmentos_documento",
                columns: new[] { "ArrendatarioId", "PlantaId", "DocumentoId" });

            migrationBuilder.CreateIndex(
                name: "IX_fragmentos_documento_DocumentoId_NumeroPagina_IndiceFragmen~",
                table: "fragmentos_documento",
                columns: new[] { "DocumentoId", "NumeroPagina", "IndiceFragmento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mensajes_conversacion_ConversacionId",
                table: "mensajes_conversacion",
                column: "ConversacionId");

            migrationBuilder.CreateIndex(
                name: "IX_plantas_ArrendatarioId_Codigo",
                table: "plantas",
                columns: new[] { "ArrendatarioId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trazas_recuperacion_FragmentoId",
                table: "trazas_recuperacion",
                column: "FragmentoId");

            migrationBuilder.CreateIndex(
                name: "IX_trazas_recuperacion_MensajeId_Posicion",
                table: "trazas_recuperacion",
                columns: new[] { "MensajeId", "Posicion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activos");

            migrationBuilder.DropTable(
                name: "trazas_recuperacion");

            migrationBuilder.DropTable(
                name: "fragmentos_documento");

            migrationBuilder.DropTable(
                name: "mensajes_conversacion");

            migrationBuilder.DropTable(
                name: "documentos_mantenimiento");

            migrationBuilder.DropTable(
                name: "conversaciones");

            migrationBuilder.DropTable(
                name: "plantas");

            migrationBuilder.DropTable(
                name: "arrendatarios");
        }
    }
}
