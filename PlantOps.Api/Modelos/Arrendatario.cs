namespace PlantOps.Api.Modelos;

public sealed class Arrendatario
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; set; }

    public ICollection<Planta> Plantas { get; set; } = new List<Planta>();
}
