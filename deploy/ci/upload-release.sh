#!/usr/bin/env bash
# Sube una versión de la web al VPS y la pone en marcha (F1-19). La usa
# .github/workflows/deploy.yml; también vale a mano.
#
#   deploy/ci/upload-release.sh --host 1.2.3.4 --environment test --dist Comgas.Front/dist \
#     [--release 20261214120000-abc1234] [--user deploy] [--port 22] [--key ~/.ssh/comgas_deploy] \
#     [--known-hosts fichero]
#
# Se sube primero a releases/.subiendo-<versión> y solo cuando está completa pasa
# a releases/<versión>: comgas-release nunca ve una versión a medias. Si algo falla,
# la versión activa sigue siendo la anterior.
#
# Si no llega a conectar, lo reintenta: COMGAS_SSH_ATTEMPTS intentos (3) con
# COMGAS_SSH_RETRY_DELAY segundos entre ellos (20).
set -euo pipefail

host=""
environment=""
dist=""
release=""
user="deploy"
port="22"
key=""
known_hosts=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --host) host="$2"; shift 2 ;;
    --environment) environment="$2"; shift 2 ;;
    --dist) dist="$2"; shift 2 ;;
    --release) release="$2"; shift 2 ;;
    --user) user="$2"; shift 2 ;;
    --port) port="$2"; shift 2 ;;
    --key) key="$2"; shift 2 ;;
    --known-hosts) known_hosts="$2"; shift 2 ;;
    -h | --help) sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; exit 2 ;;
  esac
done

fail() { echo "upload-release: $*" >&2; exit 1; }
[[ -n "$host" ]] || fail "falta --host"
[[ "$environment" == "test" || "$environment" == "production" ]] || fail "--environment debe ser test o production"
[[ -f "${dist}/index.html" ]] || fail "no hay ${dist}/index.html: ¿falta el build?"
if [[ -z "$release" ]]; then
  release="$(date -u +%Y%m%d%H%M%S)-$(git rev-parse --short=7 HEAD)"
fi
[[ "$release" =~ ^[0-9]{14}-[0-9a-f]{7,40}$ ]] || fail "versión no válida: ${release}"

ssh_opts=(-p "$port" -o BatchMode=yes -o ConnectTimeout=15)
[[ -n "$key" ]] && ssh_opts+=(-i "$key" -o IdentitiesOnly=yes)
if [[ -n "$known_hosts" ]]; then
  ssh_opts+=(-o "UserKnownHostsFile=${known_hosts}" -o StrictHostKeyChecking=yes)
fi
target="${user}@${host}"
releases="/var/www/comgas/${environment}/releases"
partial="${releases}/.subiendo-${release}"

# Un corte de red puntual entre GitHub y el VPS no debe tumbar el despliegue. ssh y
# rsync salen con 255 cuando no llegan a conectar o se corta la conexión; con
# cualquier otro código (clave rechazada, huella distinta, error en el servidor) no
# se reintenta. Solo se reintenta lo que se puede repetir sin efectos: la prueba de
# conexión y la subida a la carpeta temporal. La activación va una sola vez.
attempts="${COMGAS_SSH_ATTEMPTS:-3}"
retry_delay="${COMGAS_SSH_RETRY_DELAY:-20}"
with_retries() { # with_retries <qué> <orden...>
  local what="$1" attempt=1 status
  shift
  while true; do
    if "$@"; then return 0; else status=$?; fi
    if [[ $status -ne 255 || $attempt -ge $attempts ]]; then return "$status"; fi
    echo "upload-release: ${what}: sin conexión (intento ${attempt} de ${attempts}); reintento en ${retry_delay} s" >&2
    sleep "$retry_delay"
    attempt=$((attempt + 1))
  done
}

echo "Subiendo ${release} a ${environment} (${host})"
with_retries "conexión" ssh "${ssh_opts[@]}" "$target" true
with_retries "subida" rsync -rlz --delete --chmod=D755,F644 -e "ssh ${ssh_opts[*]}" "${dist}/" "${target}:${partial}/"
# shellcheck disable=SC2029 # las variables se expanden aquí a propósito
ssh "${ssh_opts[@]}" "$target" \
  "mv -T '${partial}' '${releases}/${release}' && comgas-release activate '${environment}' '${release}'"
echo "release=${release}"
