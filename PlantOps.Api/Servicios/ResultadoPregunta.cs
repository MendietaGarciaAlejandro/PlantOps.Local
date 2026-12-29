namespace PlantOps.Api.Servicios;

public sealed record FuenteRespuesta(
    string FuenteId,
    Guid DocumentoId,
    string Titulo,
    int NumeroPagina,
    Guid FragmentoId);

public sealed record ResultadoPregunta(
    string Respuesta,
    bool EvidenciaInsuficiente,
    IReadOnlyList<FuenteRespuesta> Fuentes,
    MetricasPregunta Metricas);

public sealed record MetricasPregunta(
    double TiempoEmbeddingMs,
    double TiempoRecuperacionMs,
    double? TiempoInferenciaMs,
    double TiempoTotalMs);
