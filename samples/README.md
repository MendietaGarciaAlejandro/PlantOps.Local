# Datos de muestra de PlantOps

## Corpus generado

El [generador](generar_datos.py) crea 20 manuales ficticios de tres páginas y 100 preguntas con referencias esperadas. Separa los documentos en `generados/norte` (Demo Industrial Norte, DEMO-MAD) y `generados/sur` (Demo Industrial Sur, DEMO-BAR). [El manifiesto](generados/manifiesto.json) identifica la planta de cada PDF y [las preguntas](generados/preguntas.csv) incluyen fuente, páginas, elementos esperados y abstención.

```powershell
python samples/generar_datos.py
python samples/test_generar_datos.py
```

Para crear un corpus mayor en un directorio diferente: `python samples/generar_datos.py --manuales 100 --salida samples/otra-muestra`. El número debe estar entre 2 y 1000. El resultado es determinista; usa un directorio nuevo al reducir la cantidad, para no mezclar manuales de ejecuciones anteriores.

Las preguntas y etiquetas son ejemplos generados automáticamente y están pendientes de revisión humana. Contienen plantillas repetidas y no son una medida independiente de generalización. La ejecución del generador no indexa documentos, no consulta el sistema y no demuestra precisión, abstención ni aislamiento. Registra las mediciones reales en `docs/evaluation/results.md`.

La API actual utiliza un contexto fijo de demostración: carga los PDF de cada carpeta únicamente con la configuración del tenant y planta correspondientes, en una base o entorno de pruebas apropiado. No mezcles ambos grupos en una misma configuración y no presentes esta separación por carpetas como una prueba de autorización. Las pruebas de aislamiento deben ejercitar el backend con contextos separados.

## Manual original

Usar solo documentación ficticia creada para esta demo. Se recomienda preparar un PDF multipágina llamado `manual-bomba-b104-demo.pdf` con estas secciones:

1. Identificación del activo: bomba hidráulica B-104, planta DEMO-MAD.
2. Componentes principales y rangos nominales inventados claramente como ejemplo.
3. Procedimiento genérico de inspección visual (sin instrucciones peligrosas ni valores reales aplicables a máquinas reales).
4. Historial de tres incidencias ficticias: pérdida de presión, ruido anómalo y filtro obstruido.
5. Tabla de mantenimiento preventivo.
6. Página de limitaciones: documento ficticio de demostración, no válido para operar equipos.

Incluir encabezados y número de página visibles. No usar manuales reales bajados de Internet con derechos o datos sensibles.

Preguntas de prueba sugeridas:

- ¿Qué incidencias históricas están asociadas a B-104?
- ¿Qué página describe el programa de mantenimiento preventivo?
- ¿Qué documento explica la identificación de componentes?
- ¿Qué presión exacta debe aplicarse durante una reparación? (debe abstenerse si el dato no está definido en el corpus)
- ¿Qué incidencias tiene el activo PH-03 de otra planta? (debe respetar el scope y no revelar datos)
