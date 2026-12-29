# 01 — Requisitos y alcance de PlantOps Local

## 1. Problema

El conocimiento de mantenimiento puede estar distribuido entre manuales, procedimientos, partes históricos y notas de intervención. Buscar manualmente consume tiempo y dificulta reutilizar experiencias anteriores.

## 2. Usuarios de la demo

- **Técnico:** consulta documentación de una planta y revisa fuentes.
- **Responsable de mantenimiento:** carga documentación y consulta historial.
- **Administrador de demo:** crea tenants, plantas y usuarios ficticios.

No se implementará un sistema completo de identidad corporativa en el MVP.

## 3. Casos de uso

### UC-01 — Cargar documento

Un usuario autorizado carga un PDF. El backend valida extensión, tamaño y tipo, calcula SHA-256, extrae texto por página, crea chunks y genera embeddings locales. El documento pasa por estados `Pending`, `Processing`, `Indexed` o `Failed`.

### UC-02 — Consultar conocimiento

El usuario selecciona tenant y planta (la aplicación debe obtenerlos del contexto autenticado, no fiarse de un ID enviado por el navegador), formula una pregunta y recibe respuesta y fuentes.

### UC-03 — Inspeccionar evidencia

El usuario puede abrir el documento, ver página y fragmento recuperado. Las referencias se generan desde resultados persistidos y no desde texto arbitrario del modelo.

### UC-04 — Abstenerse

Si no se recupera evidencia pertinente, el sistema responde que no puede responder basándose en la documentación indexada y sugiere qué dato/documento falta.

## 4. Historias de usuario

- Como técnico, quiero preguntar por síntomas de una máquina para localizar procedimientos y averías parecidas.
- Como responsable, quiero saber de qué manual y página procede una afirmación.
- Como administrador, quiero limitar el conocimiento por empresa y planta.
- Como evaluador, quiero medir recuperación, latencia y comportamiento ante preguntas sin respuesta.

## 5. Requisitos funcionales

- RF-01: subir PDF sintético y registrar metadatos.
- RF-02: extraer texto preservando página.
- RF-03: fragmentar texto y generar embeddings locales.
- RF-04: filtrar recuperación por tenant y planta antes de formar el contexto.
- RF-05: generar una respuesta con referencias de fuentes recuperadas.
- RF-06: almacenar historial mínimo de preguntas y respuestas.
- RF-07: mostrar error comprensible cuando Ollama no esté disponible.

## 6. Requisitos no funcionales

- RNF-01: por defecto, texto de documentos y consultas no sale de la máquina.
- RNF-02: ninguna consulta SQL se genera ni ejecuta desde el LLM.
- RNF-03: límites configurables de tamaño, chunks, top-k y timeout.
- RNF-04: logs estructurados sin volcar documentos completos ni información sensible.
- RNF-05: respuesta con fuentes y posibilidad de abstención.

## 7. Fuera de alcance

- OCR de PDFs escaneados; avisar de que el PDF no contiene texto extraíble.
- Imágenes, audio y vídeo.
- Fine-tuning.
- Reranking o búsqueda híbrida avanzada.
- Integración real con ERP/GMAO.
- Recomendaciones de reparación ejecutables o control de equipos.
- SSO, RBAC corporativo y alta disponibilidad.

## 8. Criterio de éxito

La demo demuestra el recorrido completo: documento → extracción → chunks → embeddings → recuperación filtrada → respuesta con evidencia → abstención cuando falta evidencia.
