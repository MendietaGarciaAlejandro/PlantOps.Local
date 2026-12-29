namespace PlantOps.Api.Modelos;

public sealed class TrazaRecuperacion
{
    public Guid Id { get; set; }
    public Guid MensajeId { get; set; }
    public Guid FragmentoId { get; set; }
    public double Distancia { get; set; }
    public int Posicion { get; set; }

    public MensajeConversacion Mensaje { get; set; } = null!;
    public FragmentoDocumento Fragmento { get; set; } = null!;
}
