using Pgvector;

namespace PlantOps.Api.Modelos;

public sealed class FragmentoDocumento
{
    public Guid Id { get; set; }
    public Guid ArrendatarioId { get; set; }
    public Guid PlantaId { get; set; }
    public Guid DocumentoId { get; set; }
    public int NumeroPagina { get; set; }
    public int IndiceFragmento { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public Vector Embedding { get; set; } = null!;
    public string ModeloEmbedding { get; set; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; set; }

    public DocumentoMantenimiento Documento { get; set; } = null!;
}
