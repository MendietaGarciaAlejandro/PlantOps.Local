namespace PlantOps.Api.Modelos;

public sealed class MensajeConversacion
{
    public Guid Id { get; set; }
    public Guid ConversacionId { get; set; }
    public RolMensaje Rol { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; set; }

    public Conversacion Conversacion { get; set; } = null!;
    public ICollection<TrazaRecuperacion> Trazas { get; set; } = new List<TrazaRecuperacion>();
}
