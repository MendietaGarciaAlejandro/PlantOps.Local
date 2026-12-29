using System.Text;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
    private readonly ConfiguracionOllama _configuracionOllama;
    private readonly ILogger<ServicioPreguntas> _logger;

    public ServicioPreguntas(
        PlantOpsContexto contexto,
        IClienteOllama clienteOllama,
        IProveedorContextoDemo contextoDemo,
        IOptions<ConfiguracionRag> opciones,
        IOptions<ConfiguracionOllama> opcionesOllama,
        ILogger<ServicioPreguntas> logger)
    {
        _contexto = contexto;
        _clienteOllama = clienteOllama;
        _contextoDemo = contextoDemo;
        _configuracion = opciones.Value;
        _configuracionOllama = opcionesOllama.Value;
        _logger = logger;
    }

    public async Task<ResultadoPregunta> ResponderAsync(
        string pregunta,
        CancellationToken cancellationToken)
    {
        var tiempoTotal = Stopwatch.StartNew();
        var cronometro = Stopwatch.StartNew();
        var embeddingPregunta = await _clienteOllama.GenerarEmbeddingAsync(pregunta, cancellationToken);
        var tiempoEmbeddingMs = cronometro.Elapsed.TotalMilliseconds;

        cronometro.Restart();
        var recuperados = await RecuperarAsync(
            pregunta,
            new Vector(embeddingPregunta),
            cancellationToken);
        var tiempoRecuperacionMs = cronometro.Elapsed.TotalMilliseconds;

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

            var metricasSinEvidencia = new MetricasPregunta(
                tiempoEmbeddingMs,
                tiempoRecuperacionMs,
                null,
                tiempoTotal.Elapsed.TotalMilliseconds);
            RegistrarMetricas(metricasSinEvidencia, recuperados.Count, true);

            return new ResultadoPregunta(
                respuestaSinEvidencia,
                true,
                [],
                metricasSinEvidencia);
        }

        var contextoDocumental = ConstruirContexto(recuperados);
        cronometro.Restart();
        var respuesta = await _clienteOllama.GenerarRespuestaAsync(
            pregunta,
            contextoDocumental,
            cancellationToken);
        var tiempoInferenciaMs = cronometro.Elapsed.TotalMilliseconds;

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

        var metricas = new MetricasPregunta(
            tiempoEmbeddingMs,
            tiempoRecuperacionMs,
            tiempoInferenciaMs,
            tiempoTotal.Elapsed.TotalMilliseconds);
        RegistrarMetricas(metricas, recuperados.Count, false);

        return new ResultadoPregunta(
            respuesta,
            false,
            fuentes,
            metricas);
    }

    public static bool DebeAbstenerse(
        IReadOnlyList<FragmentoRecuperado> recuperados,
        double distanciaMaxima)
    {
        return recuperados.Count == 0 ||
            !recuperados.Any(fragmento =>
                fragmento.Distancia <= distanciaMaxima || fragmento.CoincidenciaTextual);
    }

    private async Task<IReadOnlyList<FragmentoRecuperado>> RecuperarAsync(
        string pregunta,
        Vector embeddingConsulta,
        CancellationToken cancellationToken)
    {
        await _contexto.Database.OpenConnectionAsync(cancellationToken);

        await using var comando = _contexto.Database.GetDbConnection().CreateCommand();
        comando.CommandText = """
            WITH consulta_textual AS (
                SELECT plainto_tsquery('spanish', @consulta_textual) AS consulta
            ),
            vectoriales AS (
                SELECT c."Id",
                       ROW_NUMBER() OVER (
                           ORDER BY c."Embedding" <=> @consulta_embedding, c."Id") AS posicion
                FROM fragmentos_documento c
                JOIN documentos_mantenimiento d ON d."Id" = c."DocumentoId"
                WHERE c."ArrendatarioId" = @arrendatario_id
                  AND c."PlantaId" = @planta_id
                  AND d."Estado" = 'Indexado'
                  AND d."EsVersionActual" = TRUE
                ORDER BY c."Embedding" <=> @consulta_embedding, c."Id"
                LIMIT @top_k
            ),
            textuales AS (
                SELECT c."Id",
                       ROW_NUMBER() OVER (
                           ORDER BY ts_rank_cd(
                               to_tsvector('spanish', c."Contenido"),
                               consulta_textual.consulta) DESC,
                               c."Id") AS posicion
                FROM fragmentos_documento c
                JOIN documentos_mantenimiento d ON d."Id" = c."DocumentoId"
                CROSS JOIN consulta_textual
                WHERE c."ArrendatarioId" = @arrendatario_id
                  AND c."PlantaId" = @planta_id
                  AND d."Estado" = 'Indexado'
                  AND d."EsVersionActual" = TRUE
                  AND to_tsvector('spanish', c."Contenido") @@ consulta_textual.consulta
                ORDER BY ts_rank_cd(
                    to_tsvector('spanish', c."Contenido"),
                    consulta_textual.consulta) DESC,
                    c."Id"
                LIMIT @top_k
            ),
            candidatos AS (
                SELECT candidatos."Id",
                       MIN(candidatos.distancia) AS distancia,
                       MIN(candidatos.posicion_vectorial) AS posicion_vectorial,
                       MIN(candidatos.posicion_textual) AS posicion_textual,
                       BOOL_OR(candidatos.posicion_textual IS NOT NULL) AS coincidencia_textual
                FROM (
                    SELECT vectoriales."Id",
                           c."Embedding" <=> @consulta_embedding AS distancia,
                           vectoriales.posicion AS posicion_vectorial,
                           NULL::bigint AS posicion_textual
                    FROM vectoriales
                    JOIN fragmentos_documento c ON c."Id" = vectoriales."Id"
                    UNION ALL
                    SELECT textuales."Id",
                           c."Embedding" <=> @consulta_embedding AS distancia,
                           NULL::bigint AS posicion_vectorial,
                           textuales.posicion AS posicion_textual
                    FROM textuales
                    JOIN fragmentos_documento c ON c."Id" = textuales."Id"
                ) candidatos
                GROUP BY candidatos."Id"
            )
            SELECT c."Id",
                   c."DocumentoId",
                   d."Titulo",
                   c."NumeroPagina",
                   c."Contenido",
                   candidatos.distancia,
                   candidatos.coincidencia_textual
            FROM candidatos
            JOIN fragmentos_documento c ON c."Id" = candidatos."Id"
            JOIN documentos_mantenimiento d ON d."Id" = c."DocumentoId"
            ORDER BY
                COALESCE(1.0 / (60 + candidatos.posicion_vectorial), 0) +
                COALESCE(1.0 / (60 + candidatos.posicion_textual), 0) DESC,
                candidatos.distancia,
                c."Id"
            LIMIT @top_k
            """;

        var parametroTexto = comando.CreateParameter();
        parametroTexto.ParameterName = "@consulta_textual";
        parametroTexto.Value = pregunta;
        comando.Parameters.Add(parametroTexto);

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
                posicion,
                lector.GetBoolean(6)));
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

    private void RegistrarMetricas(
        MetricasPregunta metricas,
        int cantidadFragmentos,
        bool evidenciaInsuficiente)
    {
        _logger.LogInformation(
            "Consulta RAG {TraceId}: TenantId={ArrendatarioId}, PlantaId={PlantaId}, Fragmentos={CantidadFragmentos}, " +
            "Abstencion={EvidenciaInsuficiente}, ModeloEmbedding={ModeloEmbedding}, ModeloChat={ModeloChat}, " +
            "EmbeddingMs={TiempoEmbeddingMs}, RecuperacionMs={TiempoRecuperacionMs}, " +
            "InferenciaMs={TiempoInferenciaMs}, TotalMs={TiempoTotalMs}",
            Activity.Current?.TraceId.ToString(),
            _contextoDemo.ArrendatarioId,
            _contextoDemo.PlantaId,
            cantidadFragmentos,
            evidenciaInsuficiente,
            _configuracionOllama.ModeloEmbedding,
            _configuracionOllama.ModeloChat,
            metricas.TiempoEmbeddingMs,
            metricas.TiempoRecuperacionMs,
            metricas.TiempoInferenciaMs,
            metricas.TiempoTotalMs);
    }
}
