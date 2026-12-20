#!/usr/bin/env bash
# Prueba de punta a punta del VPS sin VPS (F1-18/F1-19), en un contenedor Docker con
# Ubuntu 24.04 limpio:
#   1. provision.sh (sin cortafuegos: el contenedor comparte la red de esta máquina)
#   2. contraseña de la demostración y Nginx en marcha
#   3. upload-release.sh por SSH con la clave de despliegue, como GitHub Actions
#   4. la web subida responde, con contraseña; una segunda versión y la vuelta atrás
#
#   deploy/test/test-provision.sh Comgas.Front/dist [imagen]   (imagen: ubuntu:24.04)
#
# Usa los puertos 2222 (SSH) y 80 de esta máquina. Necesita docker y ssh-keygen.
set -euo pipefail

dist="$(cd "${1:?Uso: test-provision.sh <dist> [imagen]}" && pwd)"
image="${2:-ubuntu:24.04}"
repo="$(cd "$(dirname "$0")/../.." && pwd)"
domain="energycomgas.test"
name="comgas-provision-$$"
work="$(mktemp -d)"
docker="docker"
[[ -w /var/run/docker.sock ]] || docker="sudo docker"

failures=0
check() { # check <descripción> <texto esperado> <texto obtenido>
  if grep -qiF -- "$2" <<<"$3"; then echo "ok   - $1"; else
    echo "FAIL - $1 (se esperaba: $2)"; echo "$3" | head -5 | sed 's/^/       /'; failures=$((failures + 1)); fi
}
cleanup() { $docker rm -f "$name" >/dev/null 2>&1 || true; rm -rf "$work"; }
trap cleanup EXIT

ssh-keygen -q -t ed25519 -N "" -C "despliegue-prueba" -f "${work}/deploy_key"
ssh-keygen -q -t ed25519 -N "" -C "admin-prueba" -f "${work}/admin_key"
cat >"${work}/inside.sh" <<'INSIDE'
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive
if ! grep -rqs universe /etc/apt/sources.list /etc/apt/sources.list.d/; then
  echo "deb http://archive.ubuntu.com/ubuntu noble main universe" >/etc/apt/sources.list
  echo "deb http://archive.ubuntu.com/ubuntu noble-updates main universe" >>/etc/apt/sources.list
  echo "deb http://security.ubuntu.com/ubuntu noble-security main universe" >>/etc/apt/sources.list
fi
# Como en un VPS recién entregado: root entra con la clave del administrador.
mkdir -p /root/.ssh && cp /work/admin_key.pub /root/.ssh/authorized_keys
/repo/deploy/server/provision.sh --domain "$DOMAIN" --deploy-key "$(cat /work/deploy_key.pub)" --skip-firewall
htpasswd -bB /etc/nginx/comgas-demo.htpasswd demo 'clave-de-prueba' 2>/dev/null
ssh-keygen -A >/dev/null && mkdir -p /run/sshd && /usr/sbin/sshd -p 2222
nginx
echo PREPARADO
sleep infinity
INSIDE

echo "Contenedor ${image}: provisionando (unos minutos)..."
$docker run -d --name "$name" --network host -e DOMAIN="$domain" \
  -v "${repo}:/repo:ro" -v "${work}:/work:ro" "$image" bash /work/inside.sh >/dev/null
for _ in $(seq 1 180); do
  grep -q '^PREPARADO$' <<<"$($docker logs "$name" 2>&1)" && break
  if [[ "$($docker inspect -f '{{.State.Running}}' "$name")" != "true" ]]; then
    $docker logs "$name" 2>&1 | tail -30; echo "FAIL - provision.sh"; exit 1
  fi
  sleep 5
done
logs="$($docker logs "$name" 2>&1)"
check "provision.sh termina" "PREPARADO" "$logs"
check "provision.sh: siguientes pasos" "comgas-enable-https" "$logs"

run_in() { $docker exec "$name" "$@"; }
check "deploy sin sudo" "deploy" "$(run_in id -nG deploy)"
check "deploy no está en sudo" "no" "$(grep -qw sudo <<<"$(run_in id -nG deploy)" && echo si || echo no)"
check "SSH: sin contraseñas" "passwordauthentication no" "$(run_in sshd -T 2>/dev/null)"
check "SSH: root solo con clave" "permitrootlogin without-password" "$(run_in sshd -T 2>/dev/null)"
check "Nginx: configuración válida" "successful" "$(run_in nginx -t 2>&1)"
check "Nginx: sin versión" "server_tokens off" "$(run_in nginx -T 2>/dev/null)"
check "fail2ban: configuración válida" "OK" "$(run_in fail2ban-client -t 2>&1)"
check "certbot: recarga tras renovar" "reload" "$(run_in cat /etc/letsencrypt/renewal-hooks/deploy/reload-nginx.sh)"

curl_web() { curl -s --noproxy '*' -H "Host: test.${domain}" "$@"; }
check "versión inicial: pide contraseña" "401" "$(curl_web -o /dev/null -w '%{http_code}' http://127.0.0.1/)"
check "ACME sin contraseña" "404" "$(curl_web -o /dev/null -w '%{http_code}' http://127.0.0.1/.well-known/acme-challenge/x)"

ssh-keyscan -p 2222 127.0.0.1 2>/dev/null >"${work}/known_hosts"
upload() { # upload <versión>
  "${repo}/deploy/ci/upload-release.sh" --host 127.0.0.1 --port 2222 --environment test --dist "$dist" \
    --release "$1" --key "${work}/deploy_key" --known-hosts "${work}/known_hosts" 2>&1
}
check "subida por SSH (deploy)" "release=20261214120000-aaaaaaa" "$(upload 20261214120000-aaaaaaa)"
page="$(curl_web -u demo:clave-de-prueba http://127.0.0.1/)"
check "la web subida responde" '<div id="root">' "$page"
check "rutas de la web (SPA)" '<div id="root">' "$(curl_web -u demo:clave-de-prueba http://127.0.0.1/comprar)"
check "segunda subida" "release=20261214130000-bbbbbbb" "$(upload 20261214130000-bbbbbbb)"
check "versión activa" "20261214130000-bbbbbbb" "$(run_in comgas-release current test)"
check "admin no puede sin clave" "Permission denied" \
  "$(ssh -p 2222 -o BatchMode=yes -o UserKnownHostsFile="${work}/known_hosts" -o IdentitiesOnly=yes -i "${work}/admin_key" deploy@127.0.0.1 true 2>&1 || true)"
check "vuelta atrás por SSH" "20261214120000-aaaaaaa" \
  "$(ssh -p 2222 -o BatchMode=yes -o UserKnownHostsFile="${work}/known_hosts" -o IdentitiesOnly=yes -i "${work}/deploy_key" \
    deploy@127.0.0.1 comgas-release rollback test 2>&1)"
check "deploy no toca Nginx" "Permission denied" "$(run_in runuser -u deploy -- touch /etc/nginx/x 2>&1 || true)"
check "producción intacta" "00000000000000-0000000" "$(run_in comgas-release current production)"

if [[ $failures -gt 0 ]]; then echo "Provisión: ${failures} pruebas fallan"; exit 1; fi
echo "Provisión y despliegue: todas las pruebas pasan"
