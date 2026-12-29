# 07 — Plan de implementación de PlantOps

## Orden de desarrollo

### P0 — Flujo vertical

1. Crear proyecto API y Blazor.
2. Crear PostgreSQL y activar `vector`.
3. Definir Tenant, Plant, Document, Chunk y migraciones.
4. Crear endpoint de carga de PDF.
5. Extraer texto por página.
6. Crear chunks y `IEmbeddingClient` con Ollama.
7. Guardar embeddings de 768 dimensiones.
8. Crear retriever con filtro tenant/plant.
9. Crear `ILocalChatClient` para `/api/chat`.
10. Presentar respuesta y fuentes recuperadas.

### P1 — Confiabilidad

11. Abstención calibrada.
12. Estado de ingesta y deduplicación.
13. Historial y RetrievalTrace.
14. Pruebas de aislamiento y casos negativos.
15. Logs y medición de latencias/recursos.

### P2 — Opcional

16. Búsqueda híbrida.
17. HNSW, solo si hace falta.
18. Reingesta/versionado avanzado.
19. Streaming.

## Endpoints orientativos

- `POST /api/documents` — cargar documento.
- `GET /api/documents` — listar documentos autorizados.
- `GET /api/documents/{id}/status` — estado de indexación.
- `POST /api/questions` — formular pregunta.
- `GET /api/conversations/{id}` — consultar historial.

## Comandos de entorno (ejemplo)

```powershell
ollama pull qwen3:8b
ollama pull embeddinggemma
ollama list
```

La aplicación debe comprobar la disponibilidad de Ollama y ofrecer un error claro si el servicio o modelo no está disponible.

## Definición de terminado

- Arranca desde instrucciones escritas en README.
- Se indexa un documento ficticio multipágina.
- Consulta devuelve respuesta y fuentes trazables.
- Pregunta fuera de corpus se abstiene.
- Pruebas críticas pasan.
- Captura de arquitectura y resultados incluida.
