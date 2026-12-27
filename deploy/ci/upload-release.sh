#!/usr/bin/env bash
# Sube una versión de la web (F1-19) o de la API y el worker (F2-06) al VPS y la pone
# en marcha. La usa .github/workflows/deploy.yml; también vale a mano.
#
#   deploy/ci/upload-release.sh --host 1.2.3.4 --environment test --dist Comgas.Front/dist \
#     [--kind web|api] [--release 20261214120000-abc1234] [--user deploy] [--port 22] \
#     [--key ~/.ssh/comgas_deploy] [--known-hosts fichero]
#
# --kind web (por defecto): --dist es la carpeta dist de la web; la activa comgas-release.
# --kind api: --dist tiene api/ (Comgas.Host) y worker/ (Comgas.Worker) publicados para
# linux-x64; la activa sudo comgas-api-release, que antes migra la base de datos.
#
# Se sube primero a releases/.subiendo-<versión> y solo cuando está completa pasa
# a releases/<versión>: la activación nunca ve una versión a medias. Si algo falla,
# la versión activa sigue siendo la anterior.
#
# --only-connect: solo comprueba que se puede entrar por SSH; no sube nada.
#
# Si no llega a conectar, lo reintenta: COMGAS_SSH_ATTEMPTS intentos (3) con
# COMGAS_SSH_RETRY_DELAY segundos entre ellos (20).
set -euo pipefail

host=""
kind="web"
environment=""
dist=""
release=""
user="deploy"
port="22"
key=""
known_hosts=""
only_connect=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --host) host="$2"; shift 2 ;;
    --environment) environment="$2"; shift 2 ;;
    --kind) kind="$2"; shift 2 ;;
    --dist) dist="$2"; shift 2 ;;
    --release) release="$2"; shift 2 ;;
    --user) user="$2"; shift 2 ;;
    --port) port="$2"; shift 2 ;;
    --key) key="$2"; shift 2 ;;
    --known-hosts) known_hosts="$2"; shift 2 ;;
    --only-connect) only_connect=true; shift ;;
    -h | --help) sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; exit 2 ;;
  esac
done

fail() { echo "upload-release: $*" >&2; exit 1; }
[[ -n "$host" ]] || fail "falta --host"
[[ "$environment" == "test" || "$environment" == "production" ]] || fail "--environment debe ser test o production"
[[ "$only_connect" == "true" ]] || case "$kind" in
  web) [[ -f "${dist}/index.html" ]] || fail "no hay ${dist}/index.html: ¿falta el build?" ;;
  api)
    [[ -x "${dist}/api/Comgas.Host" && -x "${dist}/worker/Comgas.Worker" ]] ||
      fail "faltan ${dist}/api/Comgas.Host o ${dist}/worker/Comgas.Worker: ¿falta dotnet publish?"
    ;;
  *) fail "--kind debe ser web o api" ;;
esac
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
if [[ "$kind" == "web" ]]; then
  releases="/var/www/comgas/${environment}/releases"
  # Ficheros de la web: solo lectura para todos.
  rsync_perms=('--chmod=D755,F644')
  activate="comgas-release activate '${environment}' '${release}'"
else
  releases="/srv/comgas/api/${environment}/releases"
  # Los ejecutables de .NET conservan su permiso de ejecución; nadie más que deploy escribe.
  rsync_perms=(--perms '--chmod=D755,Fgo-w')
  activate="sudo -n /usr/local/sbin/comgas-api-release activate '${environment}' '${release}'"
fi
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

if [[ "$only_connect" == "true" ]]; then
  with_retries "conexión" ssh "${ssh_opts[@]}" "$target" true
  echo "Conexión con ${host}: bien"
  exit 0
fi

echo "Subiendo ${kind} ${release} a ${environment} (${host})"
with_retries "conexión" ssh "${ssh_opts[@]}" "$target" true
with_retries "subida" rsync -rlz --delete "${rsync_perms[@]}" -e "ssh ${ssh_opts[*]}" "${dist}/" "${target}:${partial}/"
# shellcheck disable=SC2029 # las variables se expanden aquí a propósito
ssh "${ssh_opts[@]}" "$target" "mv -T '${partial}' '${releases}/${release}' && ${activate}"
echo "release=${release}"
