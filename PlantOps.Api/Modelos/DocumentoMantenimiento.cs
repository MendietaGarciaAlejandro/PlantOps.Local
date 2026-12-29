namespace PlantOps.Api.Modelos;

public sealed class DocumentoMantenimiento
{
    public Guid Id { get; set; }
    public Guid ArrendatarioId { get; set; }
    public Guid PlantaId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string NombreArchivo { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public int NumeroVersion { get; set; } = 1;
    public bool EsVersionActual { get; set; } = true;
    public EstadoDocumento Estado { get; set; }
    public string? MotivoFallo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }

    public Planta Planta { get; set; } = null!;
    public ICollection<FragmentoDocumento> Fragmentos { get; set; } = new List<FragmentoDocumento>();
}
