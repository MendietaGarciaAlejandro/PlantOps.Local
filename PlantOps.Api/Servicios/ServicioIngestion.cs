using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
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
    private readonly ILogger<ServicioIngestion> _logger;

    public ServicioIngestion(
        PlantOpsContexto contexto,
        IClienteOllama clienteOllama,
        IProveedorContextoDemo contextoDemo,
        Microsoft.Extensions.Options.IOptions<ConfiguracionRag> opciones,
        ILogger<ServicioIngestion> logger)
    {
        _contexto = contexto;
        _clienteOllama = clienteOllama;
        _contextoDemo = contextoDemo;
        _configuracion = opciones.Value;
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
        var duplicado = await _contexto.Documentos
            .AsNoTracking()
            .SingleOrDefaultAsync(documento =>
                documento.ArrendatarioId == _contextoDemo.ArrendatarioId &&
                documento.PlantaId == _contextoDemo.PlantaId &&
                documento.Sha256 == sha256,
                cancellationToken);

        if (duplicado is not null)
        {
            throw new InvalidOperationException($"El PDF ya está indexado como documento {duplicado.Id}.");
        }

        var documento = new DocumentoMantenimiento
        {
            Id = Guid.NewGuid(),
            ArrendatarioId = _contextoDemo.ArrendatarioId,
            PlantaId = _contextoDemo.PlantaId,
            Titulo = Path.GetFileNameWithoutExtension(nombreArchivo),
            NombreArchivo = Path.GetFileName(nombreArchivo),
            Sha256 = sha256,
            Estado = EstadoDocumento.Pendiente,
            FechaCreacion = DateTimeOffset.UtcNow
        };

        _contexto.Documentos.Add(documento);
        await _contexto.SaveChangesAsync(cancellationToken);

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
            var embeddings = await _clienteOllama.GenerarEmbeddingsAsync(textos, cancellationToken);

            for (var indice = 0; indice < fragmentos.Count; indice++)
            {
                _contexto.Fragmentos.Add(new FragmentoDocumento
                {
                    Id = Guid.NewGuid(),
                    ArrendatarioId = documento.ArrendatarioId,
                    PlantaId = documento.PlantaId,
                    DocumentoId = documento.Id,
                    NumeroPagina = fragmentos[indice].Pagina,
                    IndiceFragmento = indice,
                    Contenido = fragmentos[indice].Texto,
                    Embedding = new Vector(embeddings[indice]),
                    ModeloEmbedding = "embeddinggemma",
                    FechaCreacion = DateTimeOffset.UtcNow
                });
            }

            documento.Estado = EstadoDocumento.Indexado;
            await _contexto.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Documento {DocumentoId} indexado con {NumeroFragmentos} fragmentos",
                documento.Id,
                fragmentos.Count);

            return new ResultadoIngestion(
                documento.Id,
                EstadoDocumento.Indexado,
                paginas.Count,
                fragmentos.Count,
                null);
        }
        catch (OperationCanceledException)
        {
            documento.Estado = EstadoDocumento.Fallido;
            documento.MotivoFallo = "Operación cancelada";
            await _contexto.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception exception)
        {
            documento.Estado = EstadoDocumento.Fallido;
            documento.MotivoFallo = exception.Message.Contains("NoExtractableText", StringComparison.Ordinal)
                ? "NoExtractableText"
                : "Error de indexación";
            await _contexto.SaveChangesAsync(CancellationToken.None);

            _logger.LogError(exception, "No se pudo indexar el documento {DocumentoId}", documento.Id);
            throw;
        }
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
