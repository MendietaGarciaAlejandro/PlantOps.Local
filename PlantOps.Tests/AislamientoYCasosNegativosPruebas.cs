using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pgvector;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Controllers;
using PlantOps.Api.Modelos;
using PlantOps.Api.Servicios;

namespace PlantOps.Tests;

[Collection(ColeccionPostgreSql.NombreColeccion)]
public sealed class AislamientoYCasosNegativosPruebas : IAsyncLifetime
{
    private static readonly Guid ArrendatarioUno = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid ArrendatarioDos = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly Guid PlantaUno = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid PlantaDos = Guid.Parse("b0000000-0000-0000-0000-000000000002");
    private static readonly Guid PlantaTres = Guid.Parse("c0000000-0000-0000-0000-000000000003");
    private readonly PostgreSqlFixture _baseDatos;

    public AislamientoYCasosNegativosPruebas(PostgreSqlFixture baseDatos)
    {
        _baseDatos = baseDatos;
    }

    public Task InitializeAsync()
    {
        return _baseDatos.ResetearAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ConsultaSoloRecuperaFragmentosDeLaPlantaDelContexto()
    {
        await using var contexto = _baseDatos.CrearContexto();
        var fragmentoPermitido = Guid.NewGuid();
        var documentoPermitido = Guid.NewGuid();
        await PrepararCorpusAsync(contexto, fragmentoPermitido, documentoPermitido);

        var cliente = new ClienteOllamaFalso();
        var servicio = CrearServicioPreguntas(contexto, cliente, ArrendatarioUno, PlantaUno);
        var resultado = await servicio.ResponderAsync(
            "dato privado de otra planta",
            CancellationToken.None);

        var fuente = Assert.Single(resultado.Fuentes);
        Assert.Equal(documentoPermitido, fuente.DocumentoId);
        Assert.Equal(fragmentoPermitido, fuente.FragmentoId);
        Assert.Contains("evidencia de planta uno", cliente.ContextoEnviado);
        Assert.DoesNotContain("dato privado de otra planta", cliente.ContextoEnviado);
        Assert.DoesNotContain("dato privado de otro tenant", cliente.ContextoEnviado);
        Assert.NotNull(resultado.Metricas.TiempoInferenciaMs);
        Assert.True(resultado.Metricas.TiempoTotalMs >= resultado.Metricas.TiempoEmbeddingMs);
    }

    [Fact]
    public async Task RecuperacionHibridaPriorizaElFragmentoConCoincidenciaTextual()
    {
        await using var contexto = _baseDatos.CrearContexto();
        await PrepararArrendatariosYPlantasAsync(contexto);
        var documentoCoincidente = CrearDocumento(
            ArrendatarioUno,
            PlantaUno,
            "Manual rodamiento B-104");
        var documentoNoCoincidente = CrearDocumento(
            ArrendatarioUno,
            PlantaUno,
            "Procedimiento general");
        contexto.Documentos.AddRange(documentoCoincidente, documentoNoCoincidente);
        contexto.Fragmentos.AddRange(
            CrearFragmento(
                documentoCoincidente,
                "El rodamiento del motor B-104 presenta vibración por falta de lubricación."),
            CrearFragmento(
                documentoNoCoincidente,
                "Procedimiento general de bloqueo y etiquetado de energía eléctrica."));
        await contexto.SaveChangesAsync();

        var servicio = CrearServicioPreguntas(
            contexto,
            new ClienteOllamaFalso(),
            ArrendatarioUno,
            PlantaUno);
        var resultado = await servicio.ResponderAsync(
            "rodamiento B-104 vibración lubricación",
            CancellationToken.None);

        Assert.Equal(documentoCoincidente.Id, resultado.Fuentes[0].DocumentoId);
        Assert.False(resultado.EvidenciaInsuficiente);
    }

    [Fact]
    public async Task ReingestaVersionaElPdfYMantieneVigenteLaUltimaVersionIndexada()
    {
        await using var contexto = _baseDatos.CrearContexto();
        await PrepararArrendatariosYPlantasAsync(contexto);
        var cliente = new ClienteOllamaFalso();
        var servicioIngestion = new ServicioIngestion(
            contexto,
            cliente,
            new ProveedorContextoDemoFalso(ArrendatarioUno, PlantaUno),
            Options.Create(new ConfiguracionRag()),
            Options.Create(new ConfiguracionOllama()),
            NullLogger<ServicioIngestion>.Instance);
        var bytesVersionUno = await File.ReadAllBytesAsync(
            Path.Combine(AppContext.BaseDirectory, "samples", "manual-bomba-b104-demo.pdf"));
        byte[] bytesVersionDos = [.. bytesVersionUno, (byte)'\n'];

        var versionUno = await servicioIngestion.IngerirPdfAsync(
            "manual-versionado.pdf",
            "application/pdf",
            new MemoryStream(bytesVersionUno),
            CancellationToken.None);
        var versionDos = await servicioIngestion.IngerirPdfAsync(
            "manual-versionado.pdf",
            "application/pdf",
            new MemoryStream(bytesVersionDos),
            CancellationToken.None);
        await Assert.ThrowsAnyAsync<Exception>(() => servicioIngestion.IngerirPdfAsync(
            "manual-versionado.pdf",
            "application/pdf",
            new MemoryStream("PDF inválido"u8.ToArray()),
            CancellationToken.None));

        var versiones = await contexto.Documentos
            .AsNoTracking()
            .Where(documento => documento.PlantaId == PlantaUno)
            .OrderBy(documento => documento.NumeroVersion)
            .ToListAsync();
        Assert.Equal(1, versionUno.NumeroVersion);
        Assert.Equal(2, versionDos.NumeroVersion);
        Assert.Collection(
            versiones,
            anterior =>
            {
                Assert.Equal(versionUno.DocumentoId, anterior.Id);
                Assert.False(anterior.EsVersionActual);
                Assert.Equal(EstadoDocumento.Indexado, anterior.Estado);
            },
            actual =>
            {
                Assert.Equal(versionDos.DocumentoId, actual.Id);
                Assert.True(actual.EsVersionActual);
                Assert.Equal(EstadoDocumento.Indexado, actual.Estado);
            },
            fallido =>
            {
                Assert.Equal(3, fallido.NumeroVersion);
                Assert.False(fallido.EsVersionActual);
                Assert.Equal(EstadoDocumento.Fallido, fallido.Estado);
            });

        var servicioPreguntas = CrearServicioPreguntas(
            contexto,
            cliente,
            ArrendatarioUno,
            PlantaUno);
        var resultado = await servicioPreguntas.ResponderAsync(
            "bomba B-104",
            CancellationToken.None);

        Assert.NotEmpty(resultado.Fuentes);
        Assert.All(resultado.Fuentes, fuente => Assert.Equal(versionDos.DocumentoId, fuente.DocumentoId));
    }

    [Fact]
    public async Task ConsultaSinFragmentosDeLaPlantaSeAbstieneSinLlamarAlChat()
    {
        await using var contexto = _baseDatos.CrearContexto();
        await PrepararArrendatariosYPlantasAsync(contexto);

        var cliente = new ClienteOllamaFalso();
        var servicio = CrearServicioPreguntas(contexto, cliente, ArrendatarioUno, PlantaTres);
        var resultado = await servicio.ResponderAsync("pregunta sin corpus", CancellationToken.None);

        Assert.True(resultado.EvidenciaInsuficiente);
        Assert.Empty(resultado.Fuentes);
        Assert.Null(resultado.Metricas.TiempoInferenciaMs);
        Assert.Empty(cliente.ContextoEnviado);
    }

    [Fact]
    public async Task ListaDocumentosYEstadoOcultanDocumentosDeOtroTenant()
    {
        await using var contexto = _baseDatos.CrearContexto();
        await PrepararArrendatariosYPlantasAsync(contexto);
        var documentoPermitido = CrearDocumento(ArrendatarioUno, PlantaUno, "Manual propio");
        var documentoAjeno = CrearDocumento(ArrendatarioDos, PlantaDos, "Documento privado");
        contexto.Documentos.AddRange(documentoPermitido, documentoAjeno);
        await contexto.SaveChangesAsync();

        var controlador = CrearControladorDocumentos(contexto, ArrendatarioUno, PlantaUno);
        var accionLista = await controlador.Listar(CancellationToken.None);
        var respuestaLista = Assert.IsType<OkObjectResult>(accionLista);
        var documentosJson = System.Text.Json.JsonSerializer.Serialize(respuestaLista.Value);

        Assert.Contains(documentoPermitido.Titulo, documentosJson);
        Assert.DoesNotContain(documentoAjeno.Titulo, documentosJson);
        Assert.IsType<NotFoundResult>(
            await controlador.Estado(documentoAjeno.Id, CancellationToken.None));
    }

    [Theory]
    [InlineData("manual.txt", "text/plain", 10)]
    [InlineData("manual.pdf", "application/pdf", 0)]
    [InlineData("manual.pdf", "application/pdf", 11)]
    public async Task CargaRechazaArchivosInvalidosAntesDeLlamarAlServicio(
        string nombre,
        string tipoContenido,
        int tamano)
    {
        await using var contexto = _baseDatos.CrearContexto();
        var servicioIngestion = new ServicioIngestionFalso();
        var controlador = CrearControladorDocumentos(
            contexto,
            ArrendatarioUno,
            PlantaUno,
            servicioIngestion,
            new ConfiguracionRag { TamanoMaximoPdfBytes = 10 });
        var archivo = CrearArchivo(nombre, tipoContenido, tamano);

        var resultado = await controlador.Cargar(archivo, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(0, servicioIngestion.Llamadas);
    }

    [Fact]
    public async Task DuplicadoSeRechazaDentroDelTenantYPlantaActuales()
    {
        await using var contexto = _baseDatos.CrearContexto();
        await PrepararArrendatariosYPlantasAsync(contexto);
        var bytes = "pdf de prueba"u8.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        contexto.Documentos.Add(CrearDocumento(ArrendatarioUno, PlantaUno, "Documento existente", hash));
        contexto.Documentos.Add(CrearDocumento(ArrendatarioDos, PlantaDos, "Documento ajeno", hash));
        await contexto.SaveChangesAsync();

        var servicio = new ServicioIngestion(
            contexto,
            new ClienteOllamaFalso(),
            new ProveedorContextoDemoFalso(ArrendatarioUno, PlantaUno),
            Options.Create(new ConfiguracionRag()),
            Options.Create(new ConfiguracionOllama()),
            NullLogger<ServicioIngestion>.Instance);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.IngerirPdfAsync(
                "duplicado.pdf",
                "application/pdf",
                new MemoryStream(bytes),
                CancellationToken.None));

        Assert.Contains("ya está indexado", error.Message);
        Assert.Equal(2, await contexto.Documentos.CountAsync());
    }

    private static async Task PrepararCorpusAsync(
        PlantOps.Api.Datos.PlantOpsContexto contexto,
        Guid fragmentoPermitido,
        Guid documentoPermitido)
    {
        await PrepararArrendatariosYPlantasAsync(contexto);

        var documentoUno = CrearDocumento(ArrendatarioUno, PlantaUno, "Manual planta uno", documentoPermitido);
        var documentoOtraPlanta = CrearDocumento(ArrendatarioUno, PlantaTres, "Manual planta dos");
        var documentoOtroTenant = CrearDocumento(ArrendatarioDos, PlantaDos, "Manual tenant dos");
        contexto.Documentos.AddRange(documentoUno, documentoOtraPlanta, documentoOtroTenant);
        contexto.Fragmentos.AddRange(
            CrearFragmento(documentoUno, "evidencia de planta uno", fragmentoPermitido),
            CrearFragmento(documentoOtraPlanta, "dato privado de otra planta"),
            CrearFragmento(documentoOtroTenant, "dato privado de otro tenant"));
        await contexto.SaveChangesAsync();
    }

    private static async Task PrepararArrendatariosYPlantasAsync(
        PlantOps.Api.Datos.PlantOpsContexto contexto)
    {
        contexto.Arrendatarios.AddRange(
            new Arrendatario { Id = ArrendatarioUno, Nombre = "Tenant uno" },
            new Arrendatario { Id = ArrendatarioDos, Nombre = "Tenant dos" });
        contexto.Plantas.AddRange(
            new Planta
            {
                Id = PlantaUno,
                ArrendatarioId = ArrendatarioUno,
                Codigo = "PLANTA-1",
                Nombre = "Planta uno"
            },
            new Planta
            {
                Id = PlantaDos,
                ArrendatarioId = ArrendatarioDos,
                Codigo = "PLANTA-2",
                Nombre = "Planta dos"
            },
            new Planta
            {
                Id = PlantaTres,
                ArrendatarioId = ArrendatarioUno,
                Codigo = "PLANTA-3",
                Nombre = "Planta tres"
            });
        await contexto.SaveChangesAsync();
    }

    private static DocumentoMantenimiento CrearDocumento(
        Guid arrendatarioId,
        Guid plantaId,
        string titulo,
        Guid? id = null)
    {
        return CrearDocumento(arrendatarioId, plantaId, titulo, new string('a', 64), id);
    }

    private static DocumentoMantenimiento CrearDocumento(
        Guid arrendatarioId,
        Guid plantaId,
        string titulo,
        string sha256,
        Guid? id = null)
    {
        return new DocumentoMantenimiento
        {
            Id = id ?? Guid.NewGuid(),
            ArrendatarioId = arrendatarioId,
            PlantaId = plantaId,
            Titulo = titulo,
            NombreArchivo = $"{titulo}.pdf",
            Sha256 = sha256,
            Estado = EstadoDocumento.Indexado,
            FechaCreacion = DateTimeOffset.UtcNow
        };
    }

    private static FragmentoDocumento CrearFragmento(
        DocumentoMantenimiento documento,
        string contenido,
        Guid? id = null)
    {
        var vector = new float[768];
        vector[0] = 1;
        return new FragmentoDocumento
        {
            Id = id ?? Guid.NewGuid(),
            ArrendatarioId = documento.ArrendatarioId,
            PlantaId = documento.PlantaId,
            DocumentoId = documento.Id,
            NumeroPagina = 1,
            IndiceFragmento = 0,
            Contenido = contenido,
            Embedding = new Vector(vector),
            ModeloEmbedding = "embeddinggemma",
            FechaCreacion = DateTimeOffset.UtcNow
        };
    }

    private static ServicioPreguntas CrearServicioPreguntas(
        PlantOps.Api.Datos.PlantOpsContexto contexto,
        ClienteOllamaFalso cliente,
        Guid arrendatarioId,
        Guid plantaId)
    {
        return new ServicioPreguntas(
            contexto,
            cliente,
            new ProveedorContextoDemoFalso(arrendatarioId, plantaId),
            Options.Create(new ConfiguracionRag { TopK = 5, DistanciaMaximaAbstencion = 0.65 }),
            Options.Create(new ConfiguracionOllama()),
            NullLogger<ServicioPreguntas>.Instance);
    }

    private static DocumentosController CrearControladorDocumentos(
        PlantOps.Api.Datos.PlantOpsContexto contexto,
        Guid arrendatarioId,
        Guid plantaId,
        IServicioIngestion? servicioIngestion = null,
        ConfiguracionRag? configuracion = null)
    {
        return new DocumentosController(
            servicioIngestion ?? new ServicioIngestionFalso(),
            contexto,
            new ProveedorContextoDemoFalso(arrendatarioId, plantaId),
            Options.Create(configuracion ?? new ConfiguracionRag()));
    }

    private static FormFile CrearArchivo(string nombre, string tipoContenido, int tamano)
    {
        var flujo = new MemoryStream(new byte[tamano]);
        var archivo = new FormFile(flujo, 0, tamano, "archivo", nombre)
        {
            Headers = new HeaderDictionary(),
            ContentType = tipoContenido
        };
        return archivo;
    }

    private sealed class ClienteOllamaFalso : IClienteOllama
    {
        public string ContextoEnviado { get; private set; } = string.Empty;

        public Task<float[]> GenerarEmbeddingAsync(string texto, CancellationToken cancellationToken)
        {
            var vector = new float[768];
            vector[0] = 1;
            return Task.FromResult(vector);
        }

        public Task<IReadOnlyList<float[]>> GenerarEmbeddingsAsync(
            IReadOnlyList<string> textos,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<float[]>>(
                textos.Select(_ =>
                {
                    var vector = new float[768];
                    vector[0] = 1;
                    return vector;
                }).ToArray());
        }

        public Task<string> GenerarRespuestaAsync(
            string pregunta,
            string contextoDocumental,
            CancellationToken cancellationToken)
        {
            ContextoEnviado = contextoDocumental;
            return Task.FromResult("Respuesta de prueba");
        }
    }

    private sealed class ProveedorContextoDemoFalso(Guid arrendatarioId, Guid plantaId)
        : IProveedorContextoDemo
    {
        public Guid ArrendatarioId { get; } = arrendatarioId;
        public Guid PlantaId { get; } = plantaId;
    }

    private sealed class ServicioIngestionFalso : IServicioIngestion
    {
        public int Llamadas { get; private set; }

        public Task<ResultadoIngestion> IngerirPdfAsync(
            string nombreArchivo,
            string tipoContenido,
            Stream contenido,
            CancellationToken cancellationToken)
        {
            Llamadas++;
            throw new InvalidOperationException("No debería invocarse en este caso.");
        }
    }
}
