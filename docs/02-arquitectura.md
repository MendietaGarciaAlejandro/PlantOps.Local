# 02 — Arquitectura de PlantOps Local

## 1. Vista lógica

```mermaid
flowchart TD
    U[Usuario / Blazor] --> API[ASP.NET Core API]
    API --> AUTH[Contexto de usuario y tenant]
    API --> RAG[Orquestador RAG]
    API --> ING[Servicio de ingesta]
    ING --> PDF[Extractor PDF por página]
    PDF --> CH[Chunker]
    CH --> EMB[Ollama Embeddings]
    EMB --> DB[(PostgreSQL + pgvector)]
    RAG --> EMB
    RAG --> RET[Retriever filtrado]
    RET --> DB
    RAG --> LLM[Ollama Chat]
    LLM --> API
    API --> U
```

## 2. Componentes

### Web (Blazor)

- Formulario de consulta.
- Selector de planta dentro de las opciones autorizadas.
- Respuesta, fuentes y panel de latencia.
- Pantalla simple de carga/estado documental.

### API (ASP.NET Core)

- Controladores/minimal endpoints.
- Validación de archivos y solicitudes.
- Autorización y contexto de tenant/plant.
- Orquestación de ingesta y RAG.
- Persistencia de conversaciones y eventos.

### Ingestion service

- Calcula SHA-256 para deduplicación.
- Extrae texto página por página.
- Omite páginas sin texto y registra advertencia.
- Divide por párrafos y límites de caracteres, intentando conservar encabezados.
- Genera embedding por chunk.
- Registra el modelo de embeddings y sus dimensiones.

### Retrieval service

- Genera embedding de consulta.
- Ejecuta búsqueda vectorial sobre chunks indexados.
- Filtra siempre por tenant y planta autorizados.
- Devuelve contenido, score/distancia y metadatos de fuente.

### Ollama adapter

- `POST /api/embed` para embeddings.
- `POST /api/chat` para generación.
- Timeout y cancelación.
- Model names y parámetros mediante configuración.
- La API local no requiere enviar credenciales a un proveedor remoto; mantener Ollama enlazado a localhost en desarrollo.

### PostgreSQL + pgvector

- Datos relacionales en PostgreSQL.
- Columna de embeddings `vector(768)` para EmbeddingGemma base.
- Para un dataset pequeño, comenzar con búsqueda vectorial exacta. Añadir HNSW solo si las mediciones lo justifican.

## 3. Configuración inicial

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "ChatModel": "qwen3:8b",
    "EmbeddingModel": "embeddinggemma",
    "RequestTimeoutSeconds": 120,
    "KeepAlive": "5m"
  },
  "Rag": {
    "TopK": 5,
    "ChunkTargetCharacters": 3000,
    "ChunkOverlapCharacters": 350,
    "MinimumSimilarity": null
  }
}
```

`MinimumSimilarity` se deja sin valor hasta calibrarlo contra el conjunto de evaluación. No copiar un umbral de internet: depende del modelo de embeddings, corpus y métrica.

## 4. Contratos internos sugeridos

```csharp
public interface IEmbeddingClient
{
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken);
}

public interface ILocalChatClient
{
    Task<LocalAnswer> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken);
}

public interface IDocumentRetriever
{
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        Guid tenantId,
        Guid plantId,
        string query,
        int topK,
        CancellationToken cancellationToken);
}
```

Los contratos son orientativos; ajustar tipos y nombres durante la implementación.

## 5. Decisiones de recuperación

- Top-k inicial: 5.
- Distancia: coseno.
- Filtrar `tenant_id`, `plant_id` y estado documental en SQL antes de construir el prompt.
- No confiar en un `tenant_id` incluido en la petición del usuario.
- Mostrar fuentes con `document_id`, título y página.
- Registrar distancia/similitud para depurar resultados.

## 6. Fallos y degradación

- Ollama no disponible: `503` controlado; no fingir una respuesta.
- Modelo no descargado: mostrar nombre configurado y guía de `ollama pull`.
- Embedding de dimensión inesperada: rechazar y registrar error; no persistir vector incompatible.
- PDF sin texto: marcar `Failed` con motivo `NoExtractableText`.
- Timeout: cancelar operación y guardar evento técnico sin texto íntegro del documento.
