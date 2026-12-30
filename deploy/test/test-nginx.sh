#!/usr/bin/env bash
# Pruebas de la configuración de Nginx generada por configure-site.sh, con un
# Nginx real en puertos altos y sin root (no hace falta VPS):
#
#   deploy/test/test-nginx.sh <carpeta dist>       # p. ej. Comgas.Front/dist
#
# Fase 1: sin certificado (solo HTTP). Fase 2: con un certificado autofirmado
# (HTTPS, redirecciones y www). Fase 3: sitio público (--public).
# /api/ de pruebas va a una API falsa (python3) que devuelve lo que recibe.
# Con KEEP_RUNNING=1 deja Nginx en marcha con HTTPS para las pruebas de Playwright
# (ver docs/runbook.md) y escribe su carpeta en deploy/test/.nginx-prefix.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
server_dir="${here}/../server"
nginx_conf_dir="${here}/../nginx"
dist="$(cd "${1:?Indica la carpeta dist de la web}" && pwd)"
[[ -f "${dist}/index.html" ]] || { echo "No hay index.html en ${dist}" >&2; exit 2; }

domain="comgas-demo.test"
http_port="${HTTP_PORT:-18080}"
https_port="${HTTPS_PORT:-18443}"
api_port="${API_PORT:-18090}"
user="demo"
password="prueba-$(date +%s)"
prefix="$(mktemp -d)"
# Si se ejecuta como root, los procesos de Nginx corren como "nobody": tienen que poder leer.
chmod 755 "$prefix"
failures=0

api_pid=""
cleanup() {
  [[ -n "$api_pid" ]] && kill "$api_pid" 2>/dev/null
  if [[ "${KEEP_RUNNING:-0}" != "1" ]]; then
    if [[ -f "${prefix}/nginx.pid" ]]; then
      nginx -p "$prefix" -c "${prefix}/nginx.conf" -s stop 2>/dev/null || true
    fi
    rm -rf "$prefix"
  fi
}
trap cleanup EXIT

check() {
  local name="$1" expected="$2" actual="$3"
  # Sin distinguir mayúsculas: con HTTP/2 las cabeceras llegan en minúsculas.
  if [[ "${actual,,}" == *"${expected,,}"* ]]; then
    echo "ok   - ${name}"
  else
    echo "FAIL - ${name}: esperaba que contuviera '${expected}', obtuvo '${actual}'"
    failures=$((failures + 1))
  fi
}
check_absent() {
  local name="$1" unexpected="$2" actual="$3"
  if [[ "${actual,,}" != *"${unexpected,,}"* ]]; then
    echo "ok   - ${name}"
  else
    echo "FAIL - ${name}: no debía contener '${unexpected}'"
    failures=$((failures + 1))
  fi
}

# --- Estructura de un servidor, dentro de la carpeta temporal ---
mkdir -p "${prefix}"/{nginx/snippets,nginx/conf.d,www,acme/.well-known/acme-challenge,live,logs,tmp,etc}
# Como provision-api.sh: solo el entorno de pruebas tiene API en este servidor.
echo 'COMGAS_API_PORT="'"${api_port}"'"' >"${prefix}/etc/api-test.env"
# API falsa: responde con la ruta, si le llega la cabecera Authorization y el esquema.
python3 - "$api_port" <<'PY' &
import http.server, json, sys
class Api(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        body = json.dumps({"path": self.path, "authorization": "Authorization" in self.headers,
                           "proto": self.headers.get("X-Forwarded-Proto")}).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(body)
    def log_message(self, *args):
        pass
http.server.HTTPServer(("127.0.0.1", int(sys.argv[1])), Api).serve_forever()
PY
api_pid=$!
cp "${nginx_conf_dir}/comgas-ssl.conf" "${prefix}/nginx/snippets/"
cp "${nginx_conf_dir}/comgas-gzip.conf" "${prefix}/nginx/conf.d/"
htpasswd -bcB "${prefix}/htpasswd" "$user" "$password" 2>/dev/null
echo "token-de-prueba" >"${prefix}/acme/.well-known/acme-challenge/token"

for environment in test production; do
  release="20261214120000-abcdef0"
  mkdir -p "${prefix}/www/${environment}/releases/${release}"
  cp -R "${dist}/." "${prefix}/www/${environment}/releases/${release}/"
  COMGAS_WEB_ROOT="${prefix}/www" "${server_dir}/comgas-release" activate "$environment" "$release" >/dev/null
done

cat >"${prefix}/nginx.conf" <<NGINX
worker_processes 1;
pid ${prefix}/nginx.pid;
error_log ${prefix}/logs/error.log warn;
events { worker_connections 64; }
http {
    include /etc/nginx/mime.types;
    default_type application/octet-stream;
    gzip on; # como el nginx.conf de Ubuntu
    access_log ${prefix}/logs/access.log;
    client_body_temp_path ${prefix}/tmp/body;
    proxy_temp_path ${prefix}/tmp/proxy;
    fastcgi_temp_path ${prefix}/tmp/fastcgi;
    uwsgi_temp_path ${prefix}/tmp/uwsgi;
    scgi_temp_path ${prefix}/tmp/scgi;
    include ${prefix}/nginx/conf.d/*.conf;
    include ${prefix}/nginx/sites-enabled/*.conf;
}
NGINX

# Sin IPv6 en la máquina (algunos contenedores), sin escuchar en IPv6.
ipv6_flag=()
[[ -f /proc/net/if_inet6 ]] || ipv6_flag=(--no-ipv6)

configure() {
  for environment in test production; do
    "${server_dir}/configure-site.sh" --environment "$environment" --domain "$domain" \
      --nginx-dir "${prefix}/nginx" --web-root "${prefix}/www" --acme-root "${prefix}/acme" \
      --cert-dir "${prefix}/live" --htpasswd "${prefix}/htpasswd" --etc-dir "${prefix}/etc" \
      --http-port "$http_port" --https-port "$https_port" "${ipv6_flag[@]}" "$@" >/dev/null
  done
  nginx -t -p "$prefix" -c "${prefix}/nginx.conf" 2>"${prefix}/logs/test.log" ||
    { cat "${prefix}/logs/test.log"; exit 1; }
  # Parar y arrancar (y no "reload"): al recargar, los procesos viejos siguen
  # atendiendo un momento con la configuración anterior y las pruebas fallarían al azar.
  if [[ -f "${prefix}/nginx.pid" ]] && kill -0 "$(cat "${prefix}/nginx.pid")" 2>/dev/null; then
    nginx -p "$prefix" -c "${prefix}/nginx.conf" -s quit
    for _ in $(seq 1 40); do [[ -f "${prefix}/nginx.pid" ]] || break; sleep 0.25; done
  fi
  nginx -p "$prefix" -c "${prefix}/nginx.conf"
  # Espera a que los puertos respondan (al recargar, el de HTTPS tarda un poco).
  local port
  for port in "$http_port" $([[ -d "${prefix}/live/test.${domain}" ]] && echo "$https_port"); do
    for _ in $(seq 1 40); do
      curl -sk --noproxy '*' --max-time 1 -o /dev/null "http$([[ "$port" == "$https_port" ]] && echo s)://127.0.0.1:${port}/" && break
      sleep 0.25
    done
  done
}

# curl contra 127.0.0.1 con el nombre del sitio. Uso: req <esquema> <host> <ruta> [opciones curl]
req() {
  local scheme="$1" host="$2" path="$3"; shift 3
  local port="$http_port"
  [[ "$scheme" == "https" ]] && port="$https_port"
  curl -sk --noproxy '*' --max-time 5 --resolve "${host}:${port}:127.0.0.1" "$@" "${scheme}://${host}:${port}${path}"
}
status() { req "$@" -o /dev/null -w '%{http_code}'; }
headers() { req "$@" -o /dev/null -D -; }

asset_js="$(cd "$dist" && find assets -name 'index-*.js' | head -1)"
auth=(-u "${user}:${password}")

echo "# Fase 1: sin certificado (solo HTTP)"
configure
check "sin contraseña: 401" "401" "$(status http "test.${domain}" /)"
check "con contraseña: 200" "200" "$(status http "test.${domain}" / "${auth[@]}")"
h="$(headers http "test.${domain}" / "${auth[@]}")"
check "CSP: scripts solo del propio dominio" "script-src 'self'" "$h"
check "CSP: conexiones solo a la web (la API está en /api/)" "connect-src 'self'; form-action" "$h"
check "CSP: sin marcos de otros sitios" "frame-ancestors 'none'" "$h"
check "HSTS" "Strict-Transport-Security: max-age=31536000" "$h"
check "X-Content-Type-Options" "X-Content-Type-Options: nosniff" "$h"
check "Referrer-Policy" "Referrer-Policy: strict-origin-when-cross-origin" "$h"
check "demostración: noindex" "X-Robots-Tag: noindex, nofollow, noarchive" "$h"
check "index.html sin caché" "Cache-Control: no-cache" "$h"
check_absent "no dice la versión de Nginx" "Server: nginx/" "$h"
check "rutas de la web: /products devuelve la web" '<div id="root">' "$(req http "test.${domain}" /products "${auth[@]}")"
check "rutas de la web: /buy?product=x también" "200" "$(status http "test.${domain}" '/buy?product=recarga-10kg' "${auth[@]}")"
h="$(headers http "test.${domain}" "/${asset_js}" "${auth[@]}" -H 'Accept-Encoding: gzip')"
check "assets: caché de un año" "Cache-Control: public, max-age=31536000, immutable" "$h"
check "assets: también con CSP" "Content-Security-Policy:" "$h"
check "assets: comprimidos" "Content-Encoding: gzip" "$h"
check "asset que no existe: 404 (no la web)" "404" "$(status http "test.${domain}" /assets/no-existe.js "${auth[@]}")"
check_absent "asset que no existe: el 404 no se guarda en caché" "Cache-Control" "$(headers http "test.${domain}" /assets/no-existe.js "${auth[@]}")"
h="$(headers http "test.${domain}" /locales/es/translation.json "${auth[@]}")"
check "textos: sin caché" "Cache-Control: no-cache" "$h"
check "textos: JSON" "Content-Type: application/json" "$h"
check "Let's Encrypt valida sin contraseña" "token-de-prueba" "$(req http "test.${domain}" /.well-known/acme-challenge/token)"
check "producción sin certificado: www responde" "200" "$(status http "www.${domain}" / "${auth[@]}")"
check "API: también pide la contraseña" "401" "$(status http "test.${domain}" /api/health)"
api="$(req http "test.${domain}" '/api/health?x=1' "${auth[@]}")"
check "API: /api/ llega sin el prefijo" '"path": "/health?x=1"' "$api"
check "API: no recibe la contraseña de la demostración" '"authorization": false' "$api"
h="$(headers http "test.${domain}" /api/health "${auth[@]}")"
check "API: sin caché" "Cache-Control: no-store" "$h"
check "API: con las cabeceras de seguridad" "X-Content-Type-Options: nosniff" "$h"
check_absent "producción sin API: /api/ no va a la API de pruebas" '"path"' "$(req http "www.${domain}" /api/health "${auth[@]}")"

echo "# Fase 2: con certificado (HTTPS)"
for name in "test.${domain}" "www.${domain}"; do
  mkdir -p "${prefix}/live/${name}"
  san="DNS:${name}"
  [[ "$name" == www.* ]] && san="${san},DNS:${domain}"
  openssl req -x509 -newkey rsa:2048 -nodes -days 2 -subj "/CN=${name}" -addext "subjectAltName=${san}" \
    -keyout "${prefix}/live/${name}/privkey.pem" -out "${prefix}/live/${name}/fullchain.pem" 2>/dev/null
done
configure
check "HTTP redirige a HTTPS (pruebas)" "https://test.${domain}:${https_port}/products?x=1" \
  "$(headers http "test.${domain}" '/products?x=1' | grep -i '^location')"
check "Let's Encrypt sigue validando por HTTP" "token-de-prueba" "$(req http "test.${domain}" /.well-known/acme-challenge/token)"
check "HTTPS sin contraseña: 401" "401" "$(status https "test.${domain}" /)"
h="$(headers https "test.${domain}" / "${auth[@]}")"
check "HTTPS con contraseña: 200" "200" "$h"
check "HTTPS con HSTS" "Strict-Transport-Security: max-age=31536000" "$h"
check "HTTPS con CSP" "Content-Security-Policy:" "$h"
check "solo TLS 1.2 o superior" "000" "$(status https "test.${domain}" / --tlsv1.1 --tls-max 1.1)"
check "sin www redirige a www (HTTPS)" "https://www.${domain}:${https_port}/faq" \
  "$(headers https "${domain}" /faq | grep -i '^location')"
check "sin www redirige a www (HTTP)" "https://www.${domain}:${https_port}/faq" \
  "$(headers http "${domain}" /faq | grep -i '^location')"
h="$(headers https "www.${domain}" / "${auth[@]}")"
check "producción: 200" "200" "$h"
check "producción: CSP solo con la web" "connect-src 'self'; form-action" "$h"
check "API por HTTPS: sabe que la petición fue HTTPS" '"proto": "https"' "$(req https "test.${domain}" /api/health "${auth[@]}")"

if [[ "${KEEP_RUNNING:-0}" == "1" ]]; then
  echo "$prefix" >"${here}/.nginx-prefix"
  echo "Nginx sigue en marcha: https://test.${domain}:${https_port} (usuario ${user}, contraseña ${password})"
  echo "E2E_PASSWORD=${password}" >"${prefix}/credentials"
else
  echo "# Fase 3: sitio público (lanzamiento)"
  configure --public
  h="$(headers https "www.${domain}" /)"
  check "público: sin contraseña" "200" "$h"
  check_absent "público: sin noindex" "X-Robots-Tag" "$h"
  check_absent "público: la página tampoco lleva noindex" "noindex" "$(req https "www.${domain}" /)"
  robots="$(req https "www.${domain}" /robots.txt)"
  check "público: robots.txt aparta la cuenta" "Disallow: /account" "$robots"
  check_absent "público: robots.txt no cierra la web" "Disallow: /|" "$(tr '\n' '|' <<<"$robots")"
  h="$(headers https "test.${domain}" /)"
  check "pruebas sin contraseña: 200" "200" "$h"
  check "pruebas sin contraseña: sigue con noindex" "X-Robots-Tag: noindex, nofollow, noarchive" "$h"
  check "pruebas sin contraseña: la API responde" "200" "$(status https "test.${domain}" /api/health)"
fi

if ((failures > 0)); then
  echo "${failures} prueba(s) fallida(s)"
  tail -5 "${prefix}/logs/error.log" || true
  exit 1
fi
echo "Nginx: todas las pruebas pasan"
