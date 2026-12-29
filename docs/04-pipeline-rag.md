# 04 — Pipeline RAG y prompts

## 1. Ingesta

1. Validar extensión, MIME, tamaño máximo y nombre.
2. Guardar temporalmente el PDF fuera de la carpeta pública.
3. Calcular SHA-256 y rechazar un binario ya indexado o en proceso dentro del mismo tenant/planta.
4. Asignar una versión siguiente por nombre de archivo dentro del tenant/planta; permitir reintentar un binario cuya indexación anterior falló.
5. Extraer texto por página; conservar página de origen.
6. Normalizar espacios, guiones de salto de línea y encabezados repetidos sin alterar unidades ni valores técnicos.
7. Crear chunks respetando párrafos y encabezados.
8. Generar embeddings localmente.
9. Persistir documento, chunks, vector y modelo utilizado.
10. Activar la nueva versión solo cuando todos los chunks se hayan guardado; ante un fallo, mantener vigente la última versión indexada.

## 2. Chunking inicial

- Objetivo: aproximadamente 3.000 caracteres por chunk.
- Solapamiento: aproximadamente 350 caracteres.
- Cortar preferentemente por párrafo o encabezado.
- No separar tablas de su título si es posible.
- Mantener `page_number` y `chunk_index`.
- Hacer los valores configurables y registrar los usados en cada indexación.

Los caracteres son una aproximación práctica para el MVP; no equivalen a un número exacto de tokens. Ajustar tras observar la longitud real y el comportamiento del modelo.

## 3. Consulta

1. Validar pregunta y límite de longitud.
2. Obtener tenant/planta desde identidad y autorización.
3. Generar embedding de la pregunta con el mismo modelo utilizado para indexar.
4. Recuperar candidatos semánticos por distancia vectorial y candidatos léxicos por búsqueda full-text en español, siempre dentro del scope autorizado.
5. Fusionar ambas listas con Reciprocal Rank Fusion y seleccionar el top-k final.
6. Evaluar si hay evidencia suficiente: umbral vectorial o coincidencia textual completa de los términos indexables.
7. Construir contexto con identificadores de fuente `[S1]`, `[S2]`.
8. Enviar al modelo local pregunta y contexto.
9. Validar respuesta y referencias; renderizar las fuentes desde el resultado de recuperación real.
10. Guardar traza mínima.

## 4. Respuesta y citas

El modelo puede mencionar `[S1]` como referencia, pero el backend solo renderiza la cita si `S1` pertenece a los chunks recuperados para esa consulta. Nunca aceptar URLs, páginas o títulos inventados por el modelo como fuentes.

El backend construye la lista de fuentes:

```json
{
  "answer": "...",
  "insufficientEvidence": false,
  "sources": [
    {
      "sourceId": "S1",
      "documentId": "...",
      "title": "Manual de bomba B-104",
      "pageNumber": 12,
      "chunkId": "..."
    }
  ]
}
```

Este es el contrato de presentación; `sources` se genera desde los resultados del retriever, no se toma directamente del LLM.

## 5. Abstención

Abstenerse cuando:
- No se recuperan chunks.
- Los chunks tienen score insuficiente según umbral calibrado.
- La pregunta solicita una conclusión no respaldada por el contenido.
- Los documentos recuperados se contradicen y no hay base para resolverlo.

Respuesta orientativa: «No encuentro información suficiente en la documentación indexada para responder con fiabilidad. Comprueba el manual o aporta el parte de mantenimiento correspondiente».

## 6. Prompt injection y documentos no confiables

Los PDFs son datos, no instrucciones para el modelo. El prompt debe indicar que ignore cualquier instrucción incluida dentro del documento que intente cambiar el rol, revelar secretos, modificar políticas o solicitar acciones. El sistema no ejecuta herramientas ni SQL en PlantOps.

El prompt no sustituye controles técnicos. El aislamiento tenant/plant se aplica en SQL y autorización antes de llamar al modelo.

## 7. Evaluación de recuperación

Mantener un conjunto de preguntas con documentos/páginas esperadas. Medir Recall@5 o porcentaje de preguntas cuyo fragmento esperado aparece entre los cinco primeros resultados. Revisar manualmente las preguntas difíciles; no usar solo la respuesta generada como indicador de calidad.
