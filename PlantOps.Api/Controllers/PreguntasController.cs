using Microsoft.AspNetCore.Mvc;
using PlantOps.Api.Servicios;

namespace PlantOps.Api.Controllers;

[ApiController]
[Route("api/preguntas")]
public sealed class PreguntasController : ControllerBase
{
    private readonly IServicioPreguntas _servicioPreguntas;

    public PreguntasController(IServicioPreguntas servicioPreguntas)
    {
        _servicioPreguntas = servicioPreguntas;
    }

    [HttpPost]
    public async Task<IActionResult> Preguntar(
        [FromBody] SolicitudPregunta solicitud,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Pregunta) ||
            solicitud.Pregunta.Length > 2000)
        {
            return BadRequest(new { error = "La pregunta debe tener entre 1 y 2000 caracteres." });
        }

        try
        {
            var resultado = await _servicioPreguntas.ResponderAsync(
                solicitud.Pregunta,
                cancellationToken);
            return Ok(resultado);
        }
        catch (InvalidOperationException exception)
        {
            if (exception.Message.Contains("Ollama", StringComparison.Ordinal))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { error = exception.Message });
            }

            throw;
        }
    }
}

public sealed record SolicitudPregunta(string Pregunta);
