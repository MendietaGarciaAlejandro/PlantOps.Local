namespace PlantOps.Api.Configuracion;

public sealed class ConfiguracionOllama
{
    public const string NombreSeccion = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string ModeloChat { get; set; } = "qwen3:8b";
    public string ModeloEmbedding { get; set; } = "embeddinggemma";
    public int DimensionesEmbedding { get; set; } = 768;
    public int TiempoEsperaSegundos { get; set; } = 120;
}
