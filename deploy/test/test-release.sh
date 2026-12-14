#!/usr/bin/env bash
# Pruebas de comgas-release en una carpeta temporal (sin servidor).
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
release="${here}/../server/comgas-release"
COMGAS_WEB_ROOT="$(mktemp -d)"
export COMGAS_WEB_ROOT
trap 'rm -rf "$COMGAS_WEB_ROOT"' EXIT

failures=0
check() {
  local name="$1" expected="$2" actual="$3"
  if [[ "$expected" == "$actual" ]]; then
    echo "ok   - ${name}"
  else
    echo "FAIL - ${name}: esperaba '${expected}', obtuvo '${actual}'"
    failures=$((failures + 1))
  fi
}
upload() {
  mkdir -p "${COMGAS_WEB_ROOT}/$1/releases/$2"
  echo "$2" >"${COMGAS_WEB_ROOT}/$1/releases/$2/index.html"
}
served() { cat "${COMGAS_WEB_ROOT}/$1/current/index.html"; }

upload test 20261214100000-aaaaaaa
upload test 20261214110000-bbbbbbb
"$release" activate test 20261214100000-aaaaaaa >/dev/null
check "activa la primera versión" "20261214100000-aaaaaaa" "$(served test)"
"$release" activate test 20261214110000-bbbbbbb >/dev/null
check "cambia a la segunda" "20261214110000-bbbbbbb" "$(served test)"
check "current dice la activa" "20261214110000-bbbbbbb" "$("$release" current test)"
check "current es un enlace relativo" "releases/20261214110000-bbbbbbb" "$(readlink "${COMGAS_WEB_ROOT}/test/current")"
check "list marca la activa" "  20261214100000-aaaaaaa|* 20261214110000-bbbbbbb" "$("$release" list test | paste -sd'|')"

"$release" rollback test >/dev/null
check "rollback vuelve a la anterior en un paso" "20261214100000-aaaaaaa" "$(served test)"
check "la versión retirada no se lista" "* 20261214100000-aaaaaaa" "$("$release" list test | paste -sd'|')"
if "$release" rollback test 2>/dev/null; then r=0; else r=$?; fi
check "sin versión anterior, rollback falla sin tocar nada" "1|20261214100000-aaaaaaa" "${r}|$(served test)"

if "$release" activate test 20261214120000-ccccccc 2>/dev/null; then r=0; else r=$?; fi
check "no activa una versión que no existe" "1" "$r"
mkdir -p "${COMGAS_WEB_ROOT}/test/releases/20261214130000-ddddddd"
if "$release" activate test 20261214130000-ddddddd 2>/dev/null; then r=0; else r=$?; fi
check "no activa una versión sin index.html" "1|20261214100000-aaaaaaa" "${r}|$(served test)"
if "$release" activate test '../../etc' 2>/dev/null; then r=0; else r=$?; fi
check "rechaza nombres de versión raros" "1" "$r"
if "$release" activate staging 20261214100000-aaaaaaa 2>/dev/null; then r=0; else r=$?; fi
check "rechaza entornos desconocidos" "1" "$r"

for hour in 14 15 16 17 18 19; do upload production "20261214${hour}0000-eeeeee${hour: -1}"; done
"$release" activate production 20261214140000-eeeeee4 >/dev/null
for hour in 15 16 17 18 19; do "$release" activate production "20261214${hour}0000-eeeeee${hour: -1}" >/dev/null; done
check "guarda solo las 5 últimas" "5" "$("$release" list production | wc -l | tr -d ' ')"
check "los entornos no se mezclan" "20261214100000-aaaaaaa" "$(served test)"

if ((failures > 0)); then
  echo "${failures} prueba(s) fallida(s)"
  exit 1
fi
echo "comgas-release: todas las pruebas pasan"
