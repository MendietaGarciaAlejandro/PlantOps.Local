"""Genera manuales PDF y preguntas sintéticas reproducibles para PlantOps."""

import argparse
import csv
import json
from pathlib import Path


def cadena_pdf(texto):
    return texto.encode("cp1252").replace(b"\\", b"\\\\").replace(b"(", b"\\(").replace(b")", b"\\)")


def escribir_pdf(ruta, paginas):
    # PDF mínimo con fuente estándar y texto seleccionable, sin dependencias externas.
    objetos = [b"<< /Type /Catalog /Pages 2 0 R >>", None,
               b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"]
    referencias = []
    for lineas in paginas:
        pagina_id = len(objetos) + 1
        contenido_id = pagina_id + 1
        referencias.append(f"{pagina_id} 0 R")
        objetos.append(f"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >> /Contents {contenido_id} 0 R >>".encode())
        contenido = b"BT /F1 12 Tf 50 750 Td 18 TL\n" + b"\n".join(
            b"(" + cadena_pdf(linea) + b") Tj T*" for linea in lineas) + b"\nET"
        objetos.append(b"<< /Length " + str(len(contenido)).encode() + b" >>\nstream\n" + contenido + b"\nendstream")
    objetos[1] = f"<< /Type /Pages /Count {len(paginas)} /Kids [{' '.join(referencias)}] >>".encode()
    salida = bytearray(b"%PDF-1.4\n%\xe2\xe3\xcf\xd3\n")
    offsets = []
    for numero, objeto in enumerate(objetos, 1):
        offsets.append(len(salida))
        salida.extend(f"{numero} 0 obj\n".encode() + objeto + b"\nendobj\n")
    inicio_xref = len(salida)
    salida.extend(f"xref\n0 {len(objetos) + 1}\n0000000000 65535 f \n".encode())
    for offset in offsets:
        salida.extend(f"{offset:010d} 00000 n \n".encode())
    salida.extend(f"trailer\n<< /Size {len(objetos) + 1} /Root 1 0 R >>\nstartxref\n{inicio_xref}\n%%EOF\n".encode())
    ruta.write_bytes(salida)


def generar(cantidad, salida):
    salida.mkdir(parents=True, exist_ok=True)
    existentes = {p.name for grupo in ("norte", "sur") if (salida / grupo).exists()
                  for p in (salida / grupo).glob("manual-eq-*.pdf")}
    esperados = {f"manual-eq-{numero:04d}.pdf" for numero in range(1, cantidad + 1)}
    if existentes - esperados:
        raise ValueError("La salida contiene manuales de una generación mayor; usa otro directorio de salida.")
    casos = []
    manifiesto = []
    for numero in range(1, cantidad + 1):
        codigo = f"EQ-{numero:04d}"
        nombre = f"manual-{codigo.lower()}.pdf"
        planta = "DEMO-MAD" if numero % 2 else "DEMO-BAR"
        tenant = "Demo Industrial Norte" if numero % 2 else "Demo Industrial Sur"
        grupo = "norte" if numero % 2 else "sur"
        directorio = salida / grupo
        directorio.mkdir(exist_ok=True)
        incidencias = ["ruido intermitente", "vibración irregular", "lectura inconsistente"]
        incidencia = incidencias[(numero - 1) % len(incidencias)]
        paginas = [
            [f"MANUAL FICTICIO {codigo} - Página 1", "Documento sintético para pruebas, no válido para operar equipos.",
             f"Activo: {codigo}. Planta: {planta}.", "Identificación: equipo ficticio de demostración.",
             "Este documento no contiene parámetros de operación ni instrucciones de reparación."],
            [f"HISTORIAL {codigo} - Página 2", f"Incidencia registrada: {incidencia}.",
             f"Referencia histórica ficticia: HIST-{numero:04d}.",
             "El registro se conserva únicamente para una demostración documental."],
            [f"PLAN DOCUMENTAL {codigo} - Página 3", "Revisión documental: comprobar que el historial esté completo.",
             f"Responsable ficticio del registro: Equipo-{numero:04d}.",
             "No se documentan valores de presión, temperatura ni órdenes de intervención."],
        ]
        escribir_pdf(directorio / nombre, paginas)
        manifiesto.append({"archivo": f"{grupo}/{nombre}", "tenant": tenant, "planta": planta, "activo": codigo})
        for tipo, pregunta, pagina, esperado, abstencion in [
            ("identificacion", f"¿En qué planta está el activo {codigo}?", "1", planta, "no"),
            ("incidencia", f"¿Qué incidencia histórica se registró para {codigo}?", "2", incidencia, "no"),
            ("referencia", f"¿Cuál es la referencia histórica del equipo {codigo}?", "2", f"HIST-{numero:04d}", "no"),
            ("varias_paginas", f"¿En qué planta está {codigo} y qué incidencia histórica consta?", "1,2", f"{planta}; {incidencia}", "no"),
            ("sin_evidencia", f"¿Qué presión exacta de reparación se indica para {codigo}?", "", "No documentada", "si"),
        ]:
            casos.append({"id": f"{codigo}-{tipo}", "tenant": tenant, "planta": planta,
                          "pregunta": pregunta, "documento": nombre if pagina else "",
                          "paginas": pagina, "elementos_esperados": esperado,
                          "abstencion": abstencion, "revision": "pendiente"})
    campos = ["id", "tenant", "planta", "pregunta", "documento", "paginas", "elementos_esperados", "abstencion", "revision"]
    with (salida / "preguntas.csv").open("w", encoding="utf-8", newline="") as archivo:
        escritor = csv.DictWriter(archivo, fieldnames=campos, delimiter=";", lineterminator="\n")
        escritor.writeheader()
        escritor.writerows(casos)
    (salida / "manifiesto.json").write_text(json.dumps(manifiesto, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Generados {len(manifiesto)} manuales y {len(casos)} preguntas en {salida}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manuales", type=int, default=20)
    parser.add_argument("--salida", type=Path, default=Path(__file__).resolve().parent / "generados")
    opciones = parser.parse_args()
    if not 2 <= opciones.manuales <= 1000:
        parser.error("--manuales debe estar entre 2 y 1000.")
    generar(opciones.manuales, opciones.salida)


if __name__ == "__main__":
    main()
