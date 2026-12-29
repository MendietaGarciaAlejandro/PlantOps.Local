using PlantOps.Api.Modelos;

namespace PlantOps.Api.Servicios;

public sealed record ResultadoIngestion(
    Guid DocumentoId,
    EstadoDocumento Estado,
    int NumeroPaginas,
    int NumeroFragmentos,
    string? MotivoFallo);
