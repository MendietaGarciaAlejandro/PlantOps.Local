namespace PlantOps.Api.Modelos;

public sealed class Planta
{
    public Guid Id { get; set; }
    public Guid ArrendatarioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    public Arrendatario Arrendatario { get; set; } = null!;
    public ICollection<Activo> Activos { get; set; } = new List<Activo>();
}
