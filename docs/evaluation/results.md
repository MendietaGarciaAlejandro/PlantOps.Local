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
| Suite unitaria e integración PostgreSQL | Aislamiento, acceso a estado ajeno, duplicados, cargas inválidas, abstención, ranking híbrido y versionado | 13/13 superadas |

## Muestra local de latencia y recursos

Fecha: 29/12/2026. Una consulta real a la API local preguntó por las incidencias históricas de B-104; respondió con HTTP 200, tres fuentes y sin abstención.

| Fase | Tiempo |
|---|---:|
| Embedding | 4.539 ms |
| Recuperación | 55 ms |
| Inferencia | 31.663 ms |
| Total | 36.437 ms |

En la captura posterior a la consulta, `ollama ps` indicó `qwen3:8b` (5,6 GB) y `embeddinggemma` (673 MB), ambos con 100 % GPU. El proceso de la API tuvo un working set de 116,7 MiB; los procesos `ollama` y `ollama app`, 69,9 y 58,5 MiB. El working set de proceso no representa memoria GPU.

Es una sola muestra, sin calentamiento controlado ni repetición; no es un objetivo de rendimiento ni una línea base estadística. Los logs estructurados registran las latencias, tenant/planta internos, modelo y cantidad de fragmentos, sin guardar preguntas ni contenido documental.

El umbral se fijó tras observar distancias vectoriales reales y debe recalibrarse al ampliar el corpus. Las latencias y el uso de recursos anteriores no son cifras finales.
