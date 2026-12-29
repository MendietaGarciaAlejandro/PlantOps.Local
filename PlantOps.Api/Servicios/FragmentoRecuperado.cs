namespace PlantOps.Api.Servicios;

public sealed record FragmentoRecuperado(
    Guid FragmentoId,
    Guid DocumentoId,
    string TituloDocumento,
    int NumeroPagina,
    string Contenido,
    double Distancia,
    int Posicion,
    bool CoincidenciaTextual = false);
