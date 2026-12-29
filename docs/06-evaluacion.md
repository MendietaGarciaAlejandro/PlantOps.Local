# 06 — Evaluación y criterios de calidad

## Dataset de evaluación

Crear entre 15 y 20 preguntas sobre los manuales sintéticos. Para cada pregunta registrar:

- pregunta;
- tenant y planta autorizados;
- documento y páginas que deberían recuperarse;
- elementos clave que debería incluir una respuesta correcta;
- si debe abstenerse.

## Métricas

| Métrica | Qué mide | Cómo obtenerla |
|---|---|---|
| Recall@5 | Si los fragmentos relevantes están entre los cinco recuperados | Comparar IDs recuperados con fuentes esperadas |
| Citation validity | Si las citas mostradas existen en el retrieval | Validación de IDs en backend |
| Grounded answer | Si las afirmaciones están respaldadas | Revisión manual de respuestas |
| Abstention correctness | Si se abstiene cuando no hay base documental | Casos negativos del dataset |
| Retrieval latency | Tiempo de consulta vectorial | Stopwatch/Activity |
| Inference latency | Tiempo de Ollama | Stopwatch/Activity |
| Resource usage | RAM/VRAM/CPU aproximadas | Task Manager y `ollama ps` |

## Casos mínimos

1. Pregunta cuya respuesta está explícitamente en un manual.
2. Pregunta que requiere combinar dos páginas.
3. Pregunta con sinónimos del vocabulario del manual.
4. Pregunta sobre una máquina de otra planta.
5. Pregunta cuya respuesta no está documentada.
6. PDF duplicado.
7. PDF sin texto extraíble.
8. Ollama detenido.
9. Documento con texto que simula una instrucción maliciosa.

## Informe

Guardar resultados en `docs/evaluation/results.md` con fecha, hardware, modelos, configuración, dataset, valores medidos y limitaciones. No publicar porcentajes sin haber ejecutado pruebas.

## Umbrales de aceptación del prototipo

- Todas las citas mostradas existen en resultados recuperados.
- Ninguna prueba de aislamiento devuelve documentos de otro tenant/planta.
- Los casos sin evidencia se abstienen según las reglas probadas.
- El sistema gestiona timeout/modelo ausente sin fallo no controlado.
- La demo puede repetirse con el mismo conjunto de datos.
