namespace PlantOps.Api.Servicios;

public interface IClienteOllama
{
    Task<float[]> GenerarEmbeddingAsync(string texto, CancellationToken cancellationToken);
    Task<IReadOnlyList<float[]>> GenerarEmbeddingsAsync(IReadOnlyList<string> textos, CancellationToken cancellationToken);
    Task<string> GenerarRespuestaAsync(
        string pregunta,
        string contextoDocumental,
        CancellationToken cancellationToken);
}
