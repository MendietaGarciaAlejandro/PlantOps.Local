# 05 — Seguridad y operación

## Seguridad mínima del MVP

- Mantener Ollama escuchando en loopback (`localhost`) durante desarrollo.
- No exponer el puerto 11434 a la red pública.
- Cargar documentos fuera de `wwwroot` y servirlos solo tras autorización.
- Validar MIME real, extensión, tamaño y nombre del archivo.
- Generar un nombre interno; no confiar en la ruta o el nombre suministrado.
- Usar consultas SQL parametrizadas.
- Obtener tenant/planta del contexto autenticado, no del prompt ni de valores libres enviados por UI.
- Aplicar filtro de tenant y planta en cada consulta de documentos y chunks.
- No permitir que el LLM cree SQL, ejecute comandos o acceda directamente a herramientas.
- No incluir documentos completos ni preguntas sensibles en logs.
- Usar secretos locales fuera de Git.

## Aislamiento

Para la demo, crear dos tenants ficticios y comprobar que una identidad del tenant A no puede recuperar contenido del tenant B aunque conozca el nombre del documento. En producción se requerirían controles adicionales y revisión de autorización, RLS de PostgreSQL si procede, pruebas de penetración y análisis de amenazas.

## Observabilidad

Registrar por operación:
- `trace_id`, tenant interno (no nombre real), plant ID interno.
- cantidad de chunks recuperados.
- embedding model y chat model.
- tiempo de embedding, retrieval e inferencia.
- total de tokens si el proveedor local los expone; si no, no inventar el dato.
- errores y timeout.

Evitar registrar contenido íntegro de PDF, prompt completo o credenciales.

## Recuperación y ciclo de vida

- Mantener el PDF original y sus metadatos si la política de demo lo permite.
- Backups de PostgreSQL y comprobar restauración en una base de pruebas.
- Reindexar cuando cambie el modelo de embeddings, dimensiones o estrategia de chunking.
- Marcar un documento como `Failed` si la indexación queda incompleta.
- No usar un índice parcialmente indexado como fuente fiable.

## Limitaciones

La instalación local reduce el envío de contenido a proveedores externos, pero no convierte automáticamente la solución en segura: importan el acceso al equipo, backups, logs, malware, permisos del sistema operativo y exposición de red.
