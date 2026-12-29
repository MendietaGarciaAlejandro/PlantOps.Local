# PlantOps Local

**Asistente privado de conocimiento de mantenimiento industrial con LLM local y RAG.**

PlantOps permite consultar documentación técnica sintética —manuales, procedimientos e incidencias históricas— mediante lenguaje natural. El modelo de chat y el modelo de embeddings se ejecutan localmente con Ollama. La recuperación documental y los datos se alojan en PostgreSQL + pgvector.

## Objetivo del MVP

Un usuario autorizado selecciona una planta, formula una pregunta y recibe una respuesta basada únicamente en fragmentos recuperados, con referencias a documento y página. Cuando no existe evidencia suficiente, el asistente debe abstenerse.

## Stack propuesto

- .NET 10 / ASP.NET Core Web API.
- Blazor para interfaz.
- EF Core + Npgsql.
- PostgreSQL con extensión pgvector.
- Ollama local: `qwen3:8b` para chat y `embeddinggemma` para embeddings.
- Extracción de PDF con una librería .NET como PdfPig; conservar número de página.
- xUnit para pruebas.

## Pruebas

Las pruebas de integración requieren Docker Desktop en ejecución. Crean un contenedor PostgreSQL + pgvector aislado y desechable; no usan la base de datos de desarrollo.

```powershell
dotnet test PlantOps.Tests\PlantOps.Tests.csproj
```

La suite comprueba el aislamiento de retrieval por tenant/planta, el listado y estado de documentos, duplicados, cargas inválidas, abstención, ranking híbrido, versionado de PDF y métricas de consulta.

EmbeddingGemma requiere Ollama v0.11.10 o posterior y produce vectores de 768 dimensiones en su configuración base; la columna pgvector inicial se define como `vector(768)`. Si cambias el modelo o dimensión, debes reindexar todos los chunks; no mezclar embeddings incompatibles.

## Arranque de modelos (ejemplo)

```powershell
ollama pull qwen3:8b
ollama pull embeddinggemma
ollama list
```

Comprueba que Ollama está escuchando en `http://localhost:11434`. El modelo de chat `qwen3:8b` figura en el catálogo oficial como aproximadamente 5,2 GB en variante Q4_K_M; el uso real de RAM/VRAM también depende de contexto, concurrencia y offloading. Si el rendimiento no es adecuado, probar una variante menor y medir.

## Configuración orientativa

```text
ConnectionStrings__PlantOps=Host=localhost;Port=5432;Database=plantops_local;Username=plantops;Password=<local-secret>
Ollama__BaseUrl=http://localhost:11434
Ollama__ChatModel=qwen3:8b
Ollama__EmbeddingModel=embeddinggemma
Ollama__EmbeddingDimensions=768
Rag__TopK=5
Rag__ChunkTargetCharacters=3000
Rag__ChunkOverlapCharacters=350
```

No incluir contraseñas reales en `appsettings.json` versionado. Usar User Secrets o variables de entorno.

## Flujo vertical

1. Subir PDF.
2. Extraer texto por página.
3. Dividir en chunks y asociar cada uno con tenant, planta, documento y página.
4. Generar embedding mediante Ollama `/api/embed`.
5. Guardar chunks y vectores en pgvector.
6. Embedding de la consulta.
7. Recuperar los 5 fragmentos más relevantes dentro del tenant y planta autorizados.
8. Construir prompt con contexto y pedir una respuesta fundamentada.
9. Mostrar respuesta y fuentes reales recuperadas.

## Criterios de aceptación del MVP

- Se puede indexar al menos un PDF sintético multipágina.
- Cada chunk conserva documento y número de página.
- Una consulta pertinente recupera fragmentos esperados.
- La respuesta presenta fuentes que existen en el resultado de recuperación.
- Una pregunta sin evidencia genera abstención o una respuesta explícita de insuficiencia.
- Una consulta de un tenant/planta no devuelve chunks de otro.
- Se registran duración de embedding, recuperación e inferencia.

## Documentación

- [Requisitos y alcance](docs/01-alcance.md)
- [Arquitectura](docs/02-arquitectura.md)
- [Modelo de datos](docs/03-modelo-datos.md)
- [Pipeline RAG](docs/04-pipeline-rag.md)
- [Seguridad y operación](docs/05-seguridad-operacion.md)
- [Evaluación](docs/06-evaluacion.md)
- [Plan de implementación](docs/07-plan-implementacion.md)
- [System prompt](docs/prompts/system-prompt.md)
- [Datos sintéticos](samples/README.md)

## Límites deliberados

No diagnostica definitivamente averías, no sustituye al técnico, no emite órdenes de reparación, no controla maquinaria y no garantiza que la documentación sea correcta. El prototipo no está certificado para uso industrial.
