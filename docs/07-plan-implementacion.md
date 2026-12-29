# 07 — Plan de implementación de PlantOps

## Orden de desarrollo

### P0 — Flujo vertical

1. [x] Crear proyecto API y Blazor.
2. [x] Crear PostgreSQL y activar `vector`.
3. [x] Definir Tenant, Plant, Document, Chunk y migraciones.
4. [x] Crear endpoint de carga de PDF.
5. [x] Extraer texto por página.
6. [x] Crear chunks y cliente de embeddings con Ollama.
7. [x] Guardar embeddings de 768 dimensiones.
8. [x] Crear retriever con filtro tenant/planta.
9. [x] Crear cliente de chat local con Ollama.
10. [x] Presentar respuesta y fuentes recuperadas.

### P1 — Confiabilidad

11. [x] Abstención calibrada.
12. [x] Estado de ingesta y deduplicación.
13. [x] Historial y RetrievalTrace.
14. [x] Pruebas de aislamiento y casos negativos (PostgreSQL + pgvector en Testcontainers).
15. [x] Logs y medición de latencias/recursos (muestra inicial local registrada; no es una línea base estadística).

### P2 — Opcional

16. [x] Búsqueda híbrida (ranking vectorial + full-text y Reciprocal Rank Fusion).
17. [ ] HNSW (aplazado hasta que volumen y mediciones justifiquen el índice).
18. [x] Reingesta/versionado (versiones por nombre dentro del tenant/planta; las consultas usan solo la versión vigente).
19. [ ] Streaming.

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

- [ ] Arranca desde instrucciones escritas en README.
- [x] Se indexa un documento ficticio multipágina.
- [x] Consulta devuelve respuesta y fuentes trazables.
- [x] Pregunta fuera de corpus se abstiene.
- [x] Pruebas críticas pasan.
- [ ] Captura de arquitectura y resultados incluida.
