"""Comprueba la generación reproducible y las referencias del corpus sintético."""

import csv
import hashlib
import json
import tempfile
import unittest
from pathlib import Path

from generar_datos import generar


class GeneracionPruebas(unittest.TestCase):
    def test_corpus_reproducible_y_referencias(self):
        with tempfile.TemporaryDirectory() as temporal:
            raiz = Path(temporal)
            primera, segunda = raiz / "primera", raiz / "segunda"
            generar(4, primera)
            generar(4, segunda)
            archivos = sorted(p.relative_to(primera) for p in primera.rglob("*") if p.is_file())
            for ruta in archivos:
                self.assertEqual(hashlib.sha256((primera / ruta).read_bytes()).digest(),
                                 hashlib.sha256((segunda / ruta).read_bytes()).digest())
            manifiesto = json.loads((primera / "manifiesto.json").read_text(encoding="utf-8"))
            self.assertEqual(4, len(manifiesto))
            for documento in manifiesto:
                contenido = (primera / documento["archivo"]).read_bytes()
                self.assertTrue(contenido.startswith(b"%PDF-1.4"))
                self.assertIn(b"/Count 3", contenido)
                self.assertIn(documento["activo"].encode(), contenido)
            with (primera / "preguntas.csv").open(encoding="utf-8", newline="") as archivo:
                preguntas = list(csv.DictReader(archivo, delimiter=";"))
            self.assertEqual(20, len(preguntas))
            self.assertEqual(4, sum(p["abstencion"] == "si" for p in preguntas))
            self.assertTrue(all(p["revision"] == "pendiente" for p in preguntas))

    def test_no_deja_manuales_obsoletos_al_reducir_cantidad(self):
        with tempfile.TemporaryDirectory() as temporal:
            generar(4, Path(temporal))
            with self.assertRaises(ValueError):
                generar(2, Path(temporal))


if __name__ == "__main__":
    unittest.main()
