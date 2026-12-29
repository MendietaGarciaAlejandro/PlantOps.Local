# 03 — Modelo de datos de PlantOps Local

## Entidades

| Entidad | Campos principales | Propósito |
|---|---|---|
| Tenant | Id, Name, CreatedAt | Empresa ficticia |
| Plant | Id, TenantId, Code, Name | Planta del tenant |
| Asset | Id, TenantId, PlantId, Code, Name, AssetType | Equipo industrial |
| MaintenanceDocument | Id, TenantId, PlantId, Title, FileName, Sha256, Version, IsCurrent, Status, CreatedAt | Manual/procedimiento cargado y sus versiones |
| DocumentChunk | Id, TenantId, PlantId, DocumentId, PageNumber, ChunkIndex, Content, Embedding, EmbeddingModel | Fragmento indexado |
| Conversation | Id, TenantId, PlantId, CreatedAt | Conversación |
| ConversationMessage | Id, ConversationId, Role, Content, CreatedAt | Pregunta/respuesta |
| RetrievalTrace | Id, MessageId, ChunkId, Distance, Rank | Evidencia recuperada para una respuesta |

## Relaciones

- Tenant 1:N Plant.
- Plant 1:N Asset.
- Tenant/Plant 1:N MaintenanceDocument.
- MaintenanceDocument 1:N DocumentChunk.
- Las versiones de un documento se agrupan por tenant, planta y nombre de archivo; solo una versión indexada queda vigente.
- Conversation 1:N ConversationMessage.
- ConversationMessage 1:N RetrievalTrace.

## DDL conceptual para pgvector

```sql
CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE document_chunks (
    id uuid PRIMARY KEY,
    tenant_id uuid NOT NULL,
    plant_id uuid NOT NULL,
    document_id uuid NOT NULL,
    page_number integer NOT NULL,
    chunk_index integer NOT NULL,
    content text NOT NULL,
    embedding vector(768) NOT NULL,
    embedding_model varchar(100) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (document_id, page_number, chunk_index)
);

CREATE INDEX ix_document_chunks_scope
    ON document_chunks (tenant_id, plant_id, document_id);
```

Crear las tablas y claves foráneas completas mediante migraciones EF Core. El DDL anterior solo muestra las partes relevantes para la búsqueda vectorial.

## Consulta vectorial conceptual

```sql
SELECT c.id, c.document_id, c.page_number, c.content,
       c.embedding <=> @query_embedding AS cosine_distance
FROM document_chunks c
JOIN maintenance_documents d ON d.id = c.document_id
WHERE c.tenant_id = @tenant_id
  AND c.plant_id = @plant_id
  AND d.status = 'Indexed'
ORDER BY c.embedding <=> @query_embedding
LIMIT @top_k;
```

El tenant y la planta deben derivarse del contexto autenticado del servidor. La consulta debe ejecutarse parametrizada.

## Consideraciones

- `vector(768)` corresponde al embedding base de EmbeddingGemma. Si se configura otra dimensión, cambiar migración y regenerar embeddings.
- Registrar `embedding_model` para poder detectar incompatibilidades.
- Al subir contenido distinto con el mismo nombre, crear una versión nueva y conservar la anterior. La nueva solo pasa a vigente tras indexarse completamente; si falla, la versión anterior permanece vigente.
- El retrieval solo consulta chunks de versiones vigentes.
- El hash SHA-256 permite detectar duplicados binarios, no documentos semánticamente equivalentes.
- La búsqueda exacta es adecuada para el tamaño inicial. Considerar HNSW más adelante y volver a medir recall.
