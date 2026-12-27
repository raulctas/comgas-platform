#!/usr/bin/env bash
# Pruebas de los reintentos de upload-release.sh, sin servidor: ssh y rsync falsos
# que fallan como un corte de red (código 255) o como un rechazo (otro código).
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
upload="${here}/../ci/upload-release.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

mkdir -p "${work}/bin" "${work}/dist"
echo "<!doctype html>" >"${work}/dist/index.html"

# Cada orden falsa apunta su llamada en calls.log y sale con el código que toque:
# FAKE_<ORDEN>_FAILS veces con FAKE_<ORDEN>_CODE y después con 0.
for tool in ssh rsync; do
  cat >"${work}/bin/${tool}" <<EOF
#!/usr/bin/env bash
upper="\$(echo ${tool} | tr '[:lower:]' '[:upper:]')"
fails_var="FAKE_\${upper}_FAILS"; code_var="FAKE_\${upper}_CODE"
counter="${work}/${tool}.count"
n=\$(( \$(cat "\$counter" 2>/dev/null || echo 0) + 1 ))
echo "\$n" >"\$counter"
echo "${tool} \${*: -1}" >>"${work}/calls.log"
if (( n <= \${!fails_var:-0} )); then exit "\${!code_var:-255}"; fi
exit 0
EOF
  chmod +x "${work}/bin/${tool}"
done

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

# run <variables...>: limpia los contadores y lanza la subida; deja el código en $status.
run() {
  rm -f "${work}"/*.count "${work}/calls.log"
  if env PATH="${work}/bin:${PATH}" COMGAS_SSH_RETRY_DELAY=0 "$@" \
    "$upload" --host 192.0.2.10 --environment test --dist "${work}/dist" \
    --release 20261220150000-abc1234 >"${work}/out.log" 2>&1; then
    status=0
  else
    status=$?
  fi
}
count() { grep -c "^$1 " "${work}/calls.log" || true; }

run
check "sin cortes: termina bien" "0" "$status"
check "sin cortes: prueba, sube y activa una vez" "2 1" "$(count ssh) $(count rsync)"

run FAKE_SSH_FAILS=2
check "dos cortes al conectar: termina bien al tercer intento" "0" "$status"
check "dos cortes al conectar: tres pruebas de conexión y una activación" "4" "$(count ssh)"
check "avisa de cada reintento" "2" "$(grep -c 'sin conexión' "${work}/out.log" || true)"

run FAKE_SSH_FAILS=3
check "tres cortes al conectar: se rinde con 255" "255" "$status"
check "tres cortes al conectar: no sube nada" "0" "$(count rsync)"

run FAKE_SSH_FAILS=1 FAKE_SSH_CODE=1
check "clave rechazada: falla sin reintentar" "1 1" "$status $(count ssh)"

run FAKE_RSYNC_FAILS=1
check "corte en la subida: la repite y termina bien" "0 2" "$status $(count rsync)"

run COMGAS_SSH_ATTEMPTS=1 FAKE_SSH_FAILS=1
check "COMGAS_SSH_ATTEMPTS=1: un solo intento" "255 1" "$status $(count ssh)"

rm -f "${work}"/*.count "${work}/calls.log"
if env PATH="${work}/bin:${PATH}" COMGAS_SSH_RETRY_DELAY=0 FAKE_SSH_FAILS=1 \
  "$upload" --only-connect --host 192.0.2.10 --environment test >"${work}/out.log" 2>&1; then status=0; else status=$?; fi
check "--only-connect: reintenta, entra y no sube nada" "0 2 0" "$status $(count ssh) $(count rsync)"

if ((failures > 0)); then
  echo "${failures} prueba(s) fallida(s)"
  exit 1
fi
echo "Todas las pruebas de reintentos pasan"
