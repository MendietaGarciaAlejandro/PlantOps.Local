using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Pgvector;
using PlantOps.Api.Configuracion;
using PlantOps.Api.Datos;
using PlantOps.Api.Modelos;

namespace PlantOps.Api.Servicios;

public sealed class ServicioPreguntas : IServicioPreguntas
{
    private readonly PlantOpsContexto _contexto;
    private readonly IClienteOllama _clienteOllama;
    private readonly IProveedorContextoDemo _contextoDemo;
    private readonly ConfiguracionRag _configuracion;

    public ServicioPreguntas(
        PlantOpsContexto contexto,
        IClienteOllama clienteOllama,
        IProveedorContextoDemo contextoDemo,
        Microsoft.Extensions.Options.IOptions<ConfiguracionRag> opciones)
    {
        _contexto = contexto;
        _clienteOllama = clienteOllama;
        _contextoDemo = contextoDemo;
        _configuracion = opciones.Value;
    }

    public async Task<ResultadoPregunta> ResponderAsync(
        string pregunta,
        CancellationToken cancellationToken)
    {
        var embeddingPregunta = await _clienteOllama.GenerarEmbeddingAsync(pregunta, cancellationToken);
        var recuperados = await RecuperarAsync(
            new Vector(embeddingPregunta),
            cancellationToken);

        var conversacion = new Conversacion
        {
            Id = Guid.NewGuid(),
            ArrendatarioId = _contextoDemo.ArrendatarioId,
            PlantaId = _contextoDemo.PlantaId,
            FechaCreacion = DateTimeOffset.UtcNow
        };
        _contexto.Conversaciones.Add(conversacion);

        var mensajeUsuario = new MensajeConversacion
        {
            Id = Guid.NewGuid(),
            ConversacionId = conversacion.Id,
            Rol = RolMensaje.Usuario,
            Contenido = pregunta,
            FechaCreacion = DateTimeOffset.UtcNow
        };
        _contexto.Mensajes.Add(mensajeUsuario);

        if (DebeAbstenerse(recuperados, _configuracion.DistanciaMaximaAbstencion))
        {
            var respuestaSinEvidencia =
                "No encuentro información suficiente en la documentación indexada para responder con fiabilidad.";

            var mensajeRespuesta = new MensajeConversacion
            {
                Id = Guid.NewGuid(),
                ConversacionId = conversacion.Id,
                Rol = RolMensaje.Asistente,
                Contenido = respuestaSinEvidencia,
                FechaCreacion = DateTimeOffset.UtcNow
            };
            _contexto.Mensajes.Add(mensajeRespuesta);
            await _contexto.SaveChangesAsync(cancellationToken);

            return new ResultadoPregunta(
                respuestaSinEvidencia,
                true,
                []);
        }

        var contextoDocumental = ConstruirContexto(recuperados);
        var respuesta = await _clienteOllama.GenerarRespuestaAsync(
            pregunta,
            contextoDocumental,
            cancellationToken);

        var mensajeRespuestaFinal = new MensajeConversacion
        {
            Id = Guid.NewGuid(),
            ConversacionId = conversacion.Id,
            Rol = RolMensaje.Asistente,
            Contenido = respuesta,
            FechaCreacion = DateTimeOffset.UtcNow
        };
        _contexto.Mensajes.Add(mensajeRespuestaFinal);

        for (var indice = 0; indice < recuperados.Count; indice++)
        {
            var recuperado = recuperados[indice];
            _contexto.TrazasRecuperacion.Add(new TrazaRecuperacion
            {
                Id = Guid.NewGuid(),
                MensajeId = mensajeRespuestaFinal.Id,
                FragmentoId = recuperado.FragmentoId,
                Distancia = recuperado.Distancia,
                Posicion = recuperado.Posicion
            });
        }

        await _contexto.SaveChangesAsync(cancellationToken);

        var fuentes = recuperados
            .Select(recuperado => new FuenteRespuesta(
                $"S{recuperado.Posicion}",
                recuperado.DocumentoId,
                recuperado.TituloDocumento,
                recuperado.NumeroPagina,
                recuperado.FragmentoId))
            .ToList();

        return new ResultadoPregunta(
            respuesta,
            false,
            fuentes);
    }

    public static bool DebeAbstenerse(
        IReadOnlyList<FragmentoRecuperado> recuperados,
        double distanciaMaxima)
    {
        return recuperados.Count == 0 ||
            recuperados[0].Distancia > distanciaMaxima;
    }

    private async Task<IReadOnlyList<FragmentoRecuperado>> RecuperarAsync(
        Vector embeddingConsulta,
        CancellationToken cancellationToken)
    {
        await _contexto.Database.OpenConnectionAsync(cancellationToken);

        await using var comando = _contexto.Database.GetDbConnection().CreateCommand();
        comando.CommandText = """
            SELECT c."Id",
                   c."DocumentoId",
                   d."Titulo",
                   c."NumeroPagina",
                   c."Contenido",
                   c."Embedding" <=> @consulta_embedding AS cosine_distance
            FROM fragmentos_documento c
            JOIN documentos_mantenimiento d ON d."Id" = c."DocumentoId"
            WHERE c."ArrendatarioId" = @arrendatario_id
              AND c."PlantaId" = @planta_id
              AND d."Estado" = 'Indexado'
            ORDER BY c."Embedding" <=> @consulta_embedding
            LIMIT @top_k
            """;

        var parametroEmbedding = comando.CreateParameter();
        parametroEmbedding.ParameterName = "@consulta_embedding";
        parametroEmbedding.DbType = System.Data.DbType.Object;
        parametroEmbedding.Value = embeddingConsulta;
        comando.Parameters.Add(parametroEmbedding);

        var parametroArrendatario = comando.CreateParameter();
        parametroArrendatario.ParameterName = "@arrendatario_id";
        parametroArrendatario.Value = _contextoDemo.ArrendatarioId;
        comando.Parameters.Add(parametroArrendatario);

        var parametroPlanta = comando.CreateParameter();
        parametroPlanta.ParameterName = "@planta_id";
        parametroPlanta.Value = _contextoDemo.PlantaId;
        comando.Parameters.Add(parametroPlanta);

        var parametroTopK = comando.CreateParameter();
        parametroTopK.ParameterName = "@top_k";
        parametroTopK.Value = _configuracion.TopK;
        comando.Parameters.Add(parametroTopK);

        var resultados = new List<FragmentoRecuperado>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            var posicion = resultados.Count + 1;
            resultados.Add(new FragmentoRecuperado(
                lector.GetGuid(0),
                lector.GetGuid(1),
                lector.GetString(2),
                lector.GetInt32(3),
                lector.GetString(4),
                lector.GetDouble(5),
                posicion));
        }

        return resultados;
    }

    private static string ConstruirContexto(IReadOnlyList<FragmentoRecuperado> recuperados)
    {
        var contexto = new StringBuilder();
        foreach (var recuperado in recuperados)
        {
            contexto.AppendLine($"[S{recuperado.Posicion}]");
            contexto.AppendLine($"Documento: {recuperado.TituloDocumento}");
            contexto.AppendLine($"Página: {recuperado.NumeroPagina}");
            contexto.AppendLine(recuperado.Contenido);
            contexto.AppendLine();
        }

        return contexto.ToString();
    }
}
