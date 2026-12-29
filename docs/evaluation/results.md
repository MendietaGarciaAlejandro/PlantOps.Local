# Resultados de evaluación

## Ejecución inicial

Fecha: 29/12/2026

Entorno:

- Sistema operativo: Windows
- .NET: 10.0.301
- PostgreSQL: 17 con pgvector
- Ollama: 0.40.26
- Modelo de chat: `qwen3:8b`
- Modelo de embeddings: `embeddinggemma`
- Dimensiones: 768
- Top-k: 5
- Umbral inicial de distancia máxima: 0,65

Dataset:

- PDF sintético multipágina `manual-bomba-b104-demo.pdf`
- 3 páginas
- 3 fragmentos indexados

Casos observados:

| Caso | Resultado esperado | Resultado observado |
|---|---|---|
| Incidencias históricas de B-104 | Respuesta con fuentes | Correcta; 3 fuentes recuperadas |
| Presión exacta no definida | Abstención | Abstención con `evidenciaInsuficiente=true` |
| Prueba automatizada sin evidencia | Abstención | Superada |
| Prueba automatizada con distancia 0,585 | Respuesta permitida | Superada |
| Prueba automatizada con distancia 0,672 | Abstención | Superada |

El umbral se fijó tras observar distancias vectoriales reales y debe recalibrarse al ampliar el corpus. No se han medido todavía latencias ni uso de recursos como cifras finales.
