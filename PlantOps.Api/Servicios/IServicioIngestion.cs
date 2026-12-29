namespace PlantOps.Api.Servicios;

public interface IServicioIngestion
{
    Task<ResultadoIngestion> IngerirPdfAsync(
        string nombreArchivo,
        string tipoContenido,
        Stream contenido,
        CancellationToken cancellationToken);
}
