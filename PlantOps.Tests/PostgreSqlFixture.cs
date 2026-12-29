using Microsoft.EntityFrameworkCore;
using PlantOps.Api.Datos;
using Testcontainers.PostgreSql;

namespace PlantOps.Tests;

[CollectionDefinition(NombreColeccion)]
public sealed class ColeccionPostgreSql : ICollectionFixture<PostgreSqlFixture>
{
    public const string NombreColeccion = "PostgreSQL PlantOps";
}

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder()
        .WithImage("pgvector/pgvector:pg17")
        .WithDatabase("plantops_tests")
        .WithUsername("plantops")
        .WithPassword("plantops-test-password")
        .Build();

    public DbContextOptions<PlantOpsContexto> Opciones { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        Opciones = new DbContextOptionsBuilder<PlantOpsContexto>()
            .UseNpgsql(_contenedor.GetConnectionString(), npgsql => npgsql.UseVector())
            .Options;

        await using var contexto = CrearContexto();
        await contexto.Database.MigrateAsync();
    }

    public async Task ResetearAsync()
    {
        await using var contexto = CrearContexto();
        await contexto.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE
                trazas_recuperacion,
                mensajes_conversacion,
                conversaciones,
                fragmentos_documento,
                documentos_mantenimiento,
                activos,
                plantas,
                arrendatarios
            CASCADE
            """);
    }

    public PlantOpsContexto CrearContexto()
    {
        return new PlantOpsContexto(Opciones);
    }

    public async Task DisposeAsync()
    {
        await _contenedor.DisposeAsync();
    }
}
