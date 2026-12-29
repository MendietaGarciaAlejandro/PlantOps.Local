using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Datos;
using PlantOps.Api.Servicios;

namespace PlantOps.Api.Controllers;

[ApiController]
[Route("api/documentos")]
public sealed class DocumentosController : ControllerBase
{
    private readonly IServicioIngestion _servicioIngestion;
    private readonly PlantOpsContexto _contexto;
    private readonly IProveedorContextoDemo _contextoDemo;
    private readonly ConfiguracionRag _configuracionRag;

    public DocumentosController(
        IServicioIngestion servicioIngestion,
        PlantOpsContexto contexto,
        IProveedorContextoDemo contextoDemo,
        Microsoft.Extensions.Options.IOptions<ConfiguracionRag> opciones)
    {
        _servicioIngestion = servicioIngestion;
        _contexto = contexto;
        _contextoDemo = contextoDemo;
        _configuracionRag = opciones.Value;
    }

    [HttpPost]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Cargar(
        IFormFile archivo,
        CancellationToken cancellationToken)
    {
        if (archivo is null)
        {
            return BadRequest(new { error = "Debes adjuntar un archivo PDF." });
        }

        if (!archivo.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
            archivo.ContentType != "application/pdf")
        {
            return BadRequest(new { error = "Solo se permiten archivos PDF." });
        }

        if (archivo.Length == 0 || archivo.Length > _configuracionRag.TamanoMaximoPdfBytes)
        {
            return BadRequest(new { error = "El PDF está vacío o supera el tamaño máximo." });
        }

        await using var contenido = archivo.OpenReadStream();
        try
        {
            var resultado = await _servicioIngestion.IngerirPdfAsync(
                archivo.FileName,
                archivo.ContentType,
                contenido,
                cancellationToken);

            return StatusCode(StatusCodes.Status201Created, resultado);
        }
        catch (InvalidOperationException exception)
        {
            if (exception.Message.Contains("ya está indexado", StringComparison.Ordinal))
            {
                return Conflict(new { error = exception.Message });
            }

            if (exception.Message.Contains("NoExtractableText", StringComparison.Ordinal))
            {
                return UnprocessableEntity(new { error = "El PDF no contiene texto extraíble." });
            }

            if (exception.Message.Contains("Ollama", StringComparison.Ordinal))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = exception.Message });
            }

            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "No se pudo indexar el documento." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var documentos = await _contexto.Documentos
            .AsNoTracking()
            .Where(documento =>
                documento.ArrendatarioId == _contextoDemo.ArrendatarioId &&
                documento.PlantaId == _contextoDemo.PlantaId)
            .OrderByDescending(documento => documento.FechaCreacion)
            .Select(documento => new
            {
                documento.Id,
                documento.Titulo,
                documento.NombreArchivo,
                documento.NumeroVersion,
                documento.EsVersionActual,
                Estado = documento.Estado.ToString(),
                documento.MotivoFallo,
                documento.FechaCreacion
            })
            .ToListAsync(cancellationToken);

        return Ok(documentos);
    }

    [HttpGet("{id:guid}/estado")]
    public async Task<IActionResult> Estado(Guid id, CancellationToken cancellationToken)
    {
        var documento = await _contexto.Documentos
            .AsNoTracking()
            .Where(documento =>
                documento.Id == id &&
                documento.ArrendatarioId == _contextoDemo.ArrendatarioId &&
                documento.PlantaId == _contextoDemo.PlantaId)
            .Select(documento => new
            {
                documento.Id,
                documento.NumeroVersion,
                documento.EsVersionActual,
                Estado = documento.Estado.ToString(),
                documento.MotivoFallo
            })
            .SingleOrDefaultAsync(cancellationToken);

        return documento is null ? NotFound() : Ok(documento);
    }
}
