namespace PlantOps.Api.Modelos;

public sealed class Activo
{
    public Guid Id { get; set; }
    public Guid ArrendatarioId { get; set; }
    public Guid PlantaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoActivo { get; set; } = string.Empty;

    public Planta Planta { get; set; } = null!;
}
