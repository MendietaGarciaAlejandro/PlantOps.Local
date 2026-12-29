namespace PlantOps.Api.Configuracion;

public sealed class ConfiguracionRag
{
    public const string NombreSeccion = "Rag";

    public int TopK { get; set; } = 5;
    public int CaracteresObjetivoFragmento { get; set; } = 3000;
    public int SolapamientoCaracteres { get; set; } = 350;
    public int TamanoMaximoPdfBytes { get; set; } = 20 * 1024 * 1024;
    public double DistanciaMaximaAbstencion { get; set; } = 0.65;
}
