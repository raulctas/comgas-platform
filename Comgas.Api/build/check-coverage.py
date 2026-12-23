#!/usr/bin/env python3
"""Comprueba la cobertura de la API (TST-01): 100 % de líneas y ramas en el código de Comgas.

Junta los informes Cobertura de todos los proyectos de test (cada uno cubre una parte del código) y, por cada
ensamblado, da una línea por cubierta si algún test la ejecuta, y una rama por cubierta si algún test la toma.

Uso: python3 build/check-coverage.py <carpeta con los coverage.cobertura.xml>
"""

import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

# Raíces de composición: se prueban con los tests del host, no por líneas.
EXCLUDED_PACKAGES = {"Comgas.Host", "Comgas.Worker"}
# Las bases de los propios tests (también excluidas en coverage.runsettings).
TEST_SUPPORT = {"Comgas.BuildingBlocks.Testing"}
SOURCE_DIR = Path(__file__).resolve().parent.parent / "src"
REQUIRED = 100.0


def resolve(filename: str, sources: list[str]) -> str:
    """Cada informe da las rutas relativas a sus propias carpetas de fuentes: se pasan a absolutas para juntarlos."""
    if os.path.isabs(filename):
        return os.path.normpath(filename)
    for source in sources:
        candidate = os.path.normpath(os.path.join(source, filename))
        if os.path.exists(candidate):
            return candidate
    return os.path.normpath(os.path.join(sources[0], filename)) if sources else filename


def expected_packages() -> set[str]:
    """Los ensamblados de src que tienen que salir en los informes."""
    names = {
        match.group(1).strip()
        for project in SOURCE_DIR.rglob("*.csproj")
        if (match := re.search(r"<AssemblyName>([^<]+)</AssemblyName>", project.read_text(encoding="utf-8-sig")))
    }
    return names - EXCLUDED_PACKAGES - TEST_SUPPORT


def main(results_dir: str) -> int:
    reports = sorted(Path(results_dir).rglob("coverage.cobertura.xml"))
    if not reports:
        print(f"No hay informes de cobertura en {results_dir}", file=sys.stderr)
        return 1

    # (paquete, fichero, línea) -> veces ejecutada; (paquete, fichero, línea) -> (ramas tomadas, ramas totales)
    hits: dict[tuple[str, str, int], int] = defaultdict(int)
    branches: dict[tuple[str, str, int], tuple[int, int]] = {}
    for report in reports:
        root = ET.parse(report).getroot()
        sources = [source.text or "" for source in root.iter("source")]
        for package in root.iter("package"):
            name = package.get("name", "")
            if name in EXCLUDED_PACKAGES:
                continue
            for cls in package.iter("class"):
                filename = resolve(cls.get("filename", ""), sources)
                for line in cls.iter("line"):
                    key = (name, filename, int(line.get("number", "0")))
                    hits[key] = max(hits[key], int(line.get("hits", "0")))
                    match = re.search(r"\((\d+)/(\d+)\)", line.get("condition-coverage", ""))
                    if line.get("branch") == "True" and match:
                        covered, total = int(match.group(1)), int(match.group(2))
                        previous = branches.get(key, (0, total))
                        branches[key] = (max(previous[0], covered), total)

    summary: dict[str, list[int]] = defaultdict(lambda: [0, 0, 0, 0])
    uncovered: dict[str, list[str]] = defaultdict(list)
    for (package, filename, number), count in hits.items():
        summary[package][1] += 1
        if count > 0:
            summary[package][0] += 1
        else:
            uncovered[package].append(f"{os.path.relpath(filename)}:{number}")
    for (package, filename, number), (covered, total) in branches.items():
        summary[package][2] += covered
        summary[package][3] += total
        if covered < total:
            uncovered[package].append(f"{os.path.relpath(filename)}:{number} ({covered}/{total} ramas)")

    failed = False
    print(f"{'Ensamblado':45} {'Líneas':>10} {'Ramas':>10}")
    for package in sorted(summary):
        lines_covered, lines_total, branches_covered, branches_total = summary[package]
        line_rate = 100.0 if lines_total == 0 else 100.0 * lines_covered / lines_total
        branch_rate = 100.0 if branches_total == 0 else 100.0 * branches_covered / branches_total
        ok = line_rate >= REQUIRED and branch_rate >= REQUIRED
        failed |= not ok
        print(f"{package:45} {line_rate:9.1f}% {branch_rate:9.1f}% {'' if ok else '  <- por debajo del 100 %'}")
        for location in sorted(uncovered[package]):
            print(f"    sin cubrir: {location}")

    # Coverlet se salta sin avisar los ensamblados que no sabe analizar: que falte uno también es un fallo.
    for package in sorted(expected_packages() - summary.keys()):
        failed = True
        print(f"{package:45}  <- no sale en ningún informe: no se está midiendo")

    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else "TestResults"))
