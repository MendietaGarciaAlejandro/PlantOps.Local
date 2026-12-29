using Microsoft.EntityFrameworkCore;
using PlantOps.Api.Modelos;

namespace PlantOps.Api.Datos;

public sealed class PlantOpsContexto : DbContext
{
    public PlantOpsContexto(DbContextOptions<PlantOpsContexto> opciones)
        : base(opciones)
    {
    }

    public DbSet<Arrendatario> Arrendatarios => Set<Arrendatario>();
    public DbSet<Planta> Plantas => Set<Planta>();
    public DbSet<Activo> Activos => Set<Activo>();
    public DbSet<DocumentoMantenimiento> Documentos => Set<DocumentoMantenimiento>();
    public DbSet<FragmentoDocumento> Fragmentos => Set<FragmentoDocumento>();
    public DbSet<Conversacion> Conversaciones => Set<Conversacion>();
    public DbSet<MensajeConversacion> Mensajes => Set<MensajeConversacion>();
    public DbSet<TrazaRecuperacion> TrazasRecuperacion => Set<TrazaRecuperacion>();

    protected override void OnModelCreating(ModelBuilder constructor)
    {
        constructor.HasPostgresExtension("vector");

        constructor.Entity<Arrendatario>(entidad =>
        {
            entidad.ToTable("arrendatarios");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Nombre).HasMaxLength(200).IsRequired();
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        constructor.Entity<Planta>(entidad =>
        {
            entidad.ToTable("plantas");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Codigo).HasMaxLength(50).IsRequired();
            entidad.Property(e => e.Nombre).HasMaxLength(200).IsRequired();
            entidad.HasIndex(e => new { e.ArrendatarioId, e.Codigo }).IsUnique();
            entidad.HasOne(e => e.Arrendatario)
                .WithMany(e => e.Plantas)
                .HasForeignKey(e => e.ArrendatarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        constructor.Entity<Activo>(entidad =>
        {
            entidad.ToTable("activos");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Codigo).HasMaxLength(50).IsRequired();
            entidad.Property(e => e.Nombre).HasMaxLength(200).IsRequired();
            entidad.Property(e => e.TipoActivo).HasMaxLength(100).IsRequired();
            entidad.HasIndex(e => new { e.ArrendatarioId, e.PlantaId, e.Codigo }).IsUnique();
            entidad.HasOne(e => e.Planta)
                .WithMany(e => e.Activos)
                .HasForeignKey(e => e.PlantaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        constructor.Entity<DocumentoMantenimiento>(entidad =>
        {
            entidad.ToTable("documentos_mantenimiento");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Titulo).HasMaxLength(300).IsRequired();
            entidad.Property(e => e.NombreArchivo).HasMaxLength(300).IsRequired();
            entidad.Property(e => e.Sha256).HasMaxLength(64).IsRequired();
            entidad.Property(e => e.NumeroVersion).HasDefaultValue(1);
            entidad.Property(e => e.EsVersionActual).HasDefaultValue(true);
            entidad.Property(e => e.MotivoFallo).HasMaxLength(1000);
            entidad.Property(e => e.Estado).HasConversion<string>().HasMaxLength(30);
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entidad.HasIndex(e => new { e.ArrendatarioId, e.PlantaId, e.Sha256 });
            entidad.HasIndex(e => new
                {
                    e.ArrendatarioId,
                    e.PlantaId,
                    e.NombreArchivo,
                    e.NumeroVersion
                })
                .HasDatabaseName("IX_documentos_mantenimiento_version")
                .IsUnique();
            entidad.HasIndex(e => new
                {
                    e.ArrendatarioId,
                    e.PlantaId,
                    e.NombreArchivo
                })
                .HasDatabaseName("IX_documentos_mantenimiento_version_actual")
                .HasFilter("\"EsVersionActual\" = TRUE");
            entidad.HasOne(e => e.Planta)
                .WithMany()
                .HasForeignKey(e => e.PlantaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        constructor.Entity<FragmentoDocumento>(entidad =>
        {
            entidad.ToTable("fragmentos_documento");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Contenido).IsRequired();
            entidad.Property(e => e.ModeloEmbedding).HasMaxLength(100).IsRequired();
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entidad.Property(e => e.Embedding).HasColumnType("vector(768)");
            entidad.HasIndex(e => new { e.ArrendatarioId, e.PlantaId, e.DocumentoId });
            entidad.HasIndex(e => new { e.DocumentoId, e.NumeroPagina, e.IndiceFragmento }).IsUnique();
            entidad.HasOne(e => e.Documento)
                .WithMany(e => e.Fragmentos)
                .HasForeignKey(e => e.DocumentoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        constructor.Entity<Conversacion>(entidad =>
        {
            entidad.ToTable("conversaciones");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entidad.HasOne(e => e.Planta)
                .WithMany()
                .HasForeignKey(e => e.PlantaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        constructor.Entity<MensajeConversacion>(entidad =>
        {
            entidad.ToTable("mensajes_conversacion");
            entidad.HasKey(e => e.Id);
            entidad.Property(e => e.Rol).HasConversion<string>().HasMaxLength(20);
            entidad.Property(e => e.Contenido).IsRequired();
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entidad.HasOne(e => e.Conversacion)
                .WithMany(e => e.Mensajes)
                .HasForeignKey(e => e.ConversacionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        constructor.Entity<TrazaRecuperacion>(entidad =>
        {
            entidad.ToTable("trazas_recuperacion");
            entidad.HasKey(e => e.Id);
            entidad.HasIndex(e => new { e.MensajeId, e.Posicion }).IsUnique();
            entidad.HasOne(e => e.Mensaje)
                .WithMany(e => e.Trazas)
                .HasForeignKey(e => e.MensajeId)
                .OnDelete(DeleteBehavior.Cascade);
            entidad.HasOne(e => e.Fragmento)
                .WithMany()
                .HasForeignKey(e => e.FragmentoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
