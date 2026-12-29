namespace PlantOps.Api.Modelos;

public sealed class Conversacion
{
    public Guid Id { get; set; }
    public Guid ArrendatarioId { get; set; }
    public Guid PlantaId { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Planta Planta { get; set; } = null!;
    public ICollection<MensajeConversacion> Mensajes { get; set; } = new List<MensajeConversacion>();
}
