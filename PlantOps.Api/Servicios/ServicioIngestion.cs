using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Datos;
using PlantOps.Api.Modelos;
using UglyToad.PdfPig;

namespace PlantOps.Api.Servicios;

public sealed class ServicioIngestion : IServicioIngestion
{
    private readonly PlantOpsContexto _contexto;
    private readonly IClienteOllama _clienteOllama;
    private readonly IProveedorContextoDemo _contextoDemo;
    private readonly ConfiguracionRag _configuracion;
    private readonly ConfiguracionOllama _configuracionOllama;
    private readonly ILogger<ServicioIngestion> _logger;

    public ServicioIngestion(
        PlantOpsContexto contexto,
        IClienteOllama clienteOllama,
        IProveedorContextoDemo contextoDemo,
        IOptions<ConfiguracionRag> opciones,
        IOptions<ConfiguracionOllama> opcionesOllama,
        ILogger<ServicioIngestion> logger)
    {
        _contexto = contexto;
        _clienteOllama = clienteOllama;
        _contextoDemo = contextoDemo;
        _configuracion = opciones.Value;
        _configuracionOllama = opcionesOllama.Value;
        _logger = logger;
    }

    public async Task<ResultadoIngestion> IngerirPdfAsync(
        string nombreArchivo,
        string tipoContenido,
        Stream contenido,
        CancellationToken cancellationToken)
    {
        using var memoria = new MemoryStream();
        await contenido.CopyToAsync(memoria, cancellationToken);
        var bytes = memoria.ToArray();

        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var nombreArchivoSeguro = Path.GetFileName(nombreArchivo);
        DocumentoMantenimiento documento;
        await using (var transaccion = await _contexto.Database.BeginTransactionAsync(cancellationToken))
        {
            await BloquearVersionesAsync(cancellationToken);

            var duplicado = await _contexto.Documentos
                .AsNoTracking()
                .SingleOrDefaultAsync(documentoExistente =>
                    documentoExistente.ArrendatarioId == _contextoDemo.ArrendatarioId &&
                    documentoExistente.PlantaId == _contextoDemo.PlantaId &&
                    documentoExistente.Sha256 == sha256 &&
                    documentoExistente.Estado != EstadoDocumento.Fallido,
                    cancellationToken);

            if (duplicado is not null)
            {
                throw new InvalidOperationException(
                    $"El PDF ya está indexado o en proceso como documento {duplicado.Id}.");
            }

            var ultimaVersion = await _contexto.Documentos
                .Where(documentoExistente =>
                    documentoExistente.ArrendatarioId == _contextoDemo.ArrendatarioId &&
                    documentoExistente.PlantaId == _contextoDemo.PlantaId &&
                    documentoExistente.NombreArchivo == nombreArchivoSeguro)
                .Select(documentoExistente => (int?)documentoExistente.NumeroVersion)
                .MaxAsync(cancellationToken) ?? 0;

            documento = new DocumentoMantenimiento
            {
                Id = Guid.NewGuid(),
                ArrendatarioId = _contextoDemo.ArrendatarioId,
                PlantaId = _contextoDemo.PlantaId,
                Titulo = Path.GetFileNameWithoutExtension(nombreArchivoSeguro),
                NombreArchivo = nombreArchivoSeguro,
                Sha256 = sha256,
                NumeroVersion = ultimaVersion + 1,
                EsVersionActual = false,
                Estado = EstadoDocumento.Pendiente,
                FechaCreacion = DateTimeOffset.UtcNow
            };

            _contexto.Documentos.Add(documento);
            await _contexto.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }

        documento.Estado = EstadoDocumento.Procesando;
        await _contexto.SaveChangesAsync(cancellationToken);

        try
        {
            var paginas = ExtraerPaginas(bytes);
            if (paginas.Count == 0)
            {
                throw new InvalidOperationException("NoExtractableText");
            }

            var fragmentos = CrearFragmentos(paginas);
            if (fragmentos.Count == 0)
            {
                throw new InvalidOperationException("NoExtractableText");
            }

            var textos = fragmentos.Select(fragmento => fragmento.Texto).ToArray();
            var cronometroEmbedding = Stopwatch.StartNew();
            var embeddings = await _clienteOllama.GenerarEmbeddingsAsync(textos, cancellationToken);
            var tiempoEmbeddingMs = cronometroEmbedding.Elapsed.TotalMilliseconds;

            var fragmentosDocumento = new List<FragmentoDocumento>(fragmentos.Count);
            for (var indice = 0; indice < fragmentos.Count; indice++)
            {
                fragmentosDocumento.Add(new FragmentoDocumento
                {
                    Id = Guid.NewGuid(),
                    ArrendatarioId = documento.ArrendatarioId,
                    PlantaId = documento.PlantaId,
                    DocumentoId = documento.Id,
                    NumeroPagina = fragmentos[indice].Pagina,
                    IndiceFragmento = indice,
                    Contenido = fragmentos[indice].Texto,
                    Embedding = new Vector(embeddings[indice]),
                    ModeloEmbedding = _configuracionOllama.ModeloEmbedding,
                    FechaCreacion = DateTimeOffset.UtcNow
                });
            }

            await using (var transaccion = await _contexto.Database.BeginTransactionAsync(cancellationToken))
            {
                await BloquearVersionesAsync(cancellationToken);
                await _contexto.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                     UPDATE documentos_mantenimiento
                     SET "EsVersionActual" = FALSE
                     WHERE "ArrendatarioId" = {documento.ArrendatarioId}
                       AND "PlantaId" = {documento.PlantaId}
                       AND "NombreArchivo" = {documento.NombreArchivo}
                       AND "EsVersionActual" = TRUE
                       AND "Id" <> {documento.Id}
                     """,
                    cancellationToken);

                documento.EsVersionActual = true;
                documento.Estado = EstadoDocumento.Indexado;
                _contexto.Fragmentos.AddRange(fragmentosDocumento);
                await _contexto.SaveChangesAsync(cancellationToken);
                await transaccion.CommitAsync(cancellationToken);
            }

            _logger.LogInformation(
                "Documento {DocumentoId}, versión {NumeroVersion}, indexado con {NumeroFragmentos} fragmentos. " +
                "TenantId={ArrendatarioId}, PlantaId={PlantaId}, ModeloEmbedding={ModeloEmbedding}, EmbeddingMs={TiempoEmbeddingMs}",
                documento.Id,
                documento.NumeroVersion,
                fragmentos.Count,
                documento.ArrendatarioId,
                documento.PlantaId,
                _configuracionOllama.ModeloEmbedding,
                tiempoEmbeddingMs);

            return new ResultadoIngestion(
                documento.Id,
                documento.NumeroVersion,
                EstadoDocumento.Indexado,
                paginas.Count,
                fragmentos.Count,
                null);
        }
        catch (OperationCanceledException)
        {
            DesvincularFragmentosPendientes(documento.Id);
            documento.Estado = EstadoDocumento.Fallido;
            documento.EsVersionActual = false;
            documento.MotivoFallo = "Operación cancelada";
            await _contexto.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception exception)
        {
            DesvincularFragmentosPendientes(documento.Id);
            documento.Estado = EstadoDocumento.Fallido;
            documento.EsVersionActual = false;
            documento.MotivoFallo = exception.Message.Contains("NoExtractableText", StringComparison.Ordinal)
                ? "NoExtractableText"
                : "Error de indexación";
            await _contexto.SaveChangesAsync(CancellationToken.None);

            _logger.LogError(exception, "No se pudo indexar el documento {DocumentoId}", documento.Id);
            throw;
        }
    }

    private void DesvincularFragmentosPendientes(Guid documentoId)
    {
        var pendientes = _contexto.ChangeTracker
            .Entries<FragmentoDocumento>()
            .Where(entrada =>
                entrada.Entity.DocumentoId == documentoId &&
                entrada.State == EntityState.Added)
            .ToList();

        foreach (var entrada in pendientes)
        {
            entrada.State = EntityState.Detached;
        }
    }

    private async Task BloquearVersionesAsync(CancellationToken cancellationToken)
    {
        var claveBloqueo = $"{_contextoDemo.ArrendatarioId:N}:{_contextoDemo.PlantaId:N}";
        await _contexto.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({claveBloqueo}, 0))",
            cancellationToken);
    }

    private IReadOnlyList<(int Pagina, string Texto)> ExtraerPaginas(byte[] bytes)
    {
        var paginas = new List<(int Pagina, string Texto)>();

        using var documento = PdfDocument.Open(bytes);
        foreach (var pagina in documento.GetPages())
        {
            var texto = NormalizarTexto(pagina.Text);
            if (!string.IsNullOrWhiteSpace(texto))
            {
                paginas.Add((pagina.Number, texto));
            }
        }

        return paginas;
    }

    private IReadOnlyList<(int Pagina, string Texto)> CrearFragmentos(
        IReadOnlyList<(int Pagina, string Texto)> paginas)
    {
        var fragmentos = new List<(int Pagina, string Texto)>();

        foreach (var (pagina, textoPagina) in paginas)
        {
            var parrafos = textoPagina.Split(
                ["\n\n", "\r\n\r\n"],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var acumulado = new StringBuilder();
            foreach (var parrafo in parrafos)
            {
                if (acumulado.Length > 0 &&
                    acumulado.Length + parrafo.Length > _configuracion.CaracteresObjetivoFragmento)
                {
                    fragmentos.Add((pagina, acumulado.ToString().Trim()));
                    var contenidoAnterior = acumulado.ToString();
                    var solapamiento = contenidoAnterior.Length > _configuracion.SolapamientoCaracteres
                        ? contenidoAnterior[^_configuracion.SolapamientoCaracteres..]
                        : contenidoAnterior;
                    acumulado.Clear().Append(solapamiento).Append('\n');
                }

                if (acumulado.Length > 0)
                {
                    acumulado.Append('\n');
                }

                acumulado.Append(parrafo);
            }

            if (acumulado.Length > 0)
            {
                fragmentos.Add((pagina, acumulado.ToString().Trim()));
            }
        }

        return fragmentos;
    }

    private static string NormalizarTexto(string texto)
    {
        return texto
            .Replace("\r\n", "\n")
            .Replace("-\n", "")
            .Trim();
    }
}
