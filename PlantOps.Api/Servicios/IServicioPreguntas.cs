namespace PlantOps.Api.Servicios;

public interface IServicioPreguntas
{
    Task<ResultadoPregunta> ResponderAsync(
        string pregunta,
        CancellationToken cancellationToken);
}
