#!/usr/bin/env bash
# Genera la configuración de Nginx de un entorno de la web de Comgas.
#
#   configure-site.sh --environment test|production --domain energycomgas.com [opciones]
#
# Entornos (pestaña API, Entornos):
#   test        → test.<dominio>
#   production  → www.<dominio>, y <dominio> redirige a www.
#
# Lo que aplica (Diseño de la web, Compilación y despliegue):
#   - Sirve <web-root>/<entorno>/current, el enlace a la versión activa.
#   - Todas las rutas devuelven index.html; index.html y los textos sin caché;
#     assets/ con caché de un año.
#   - CSP, HSTS, X-Content-Type-Options y Referrer-Policy en todas las respuestas.
#   - /api/ hacia la API del entorno en 127.0.0.1 (F2-06), si existe su configuración
#     (/etc/comgas/api-<entorno>.env, de provision-api.sh) o se indica --api-port.
#   - Mientras sea demostración: usuario y contraseña, y X-Robots-Tag noindex.
#     Pruebas lleva siempre noindex, también sin contraseña (--public).
#   - Si ya existe el certificado de Let's Encrypt, HTTPS y redirección desde HTTP;
#     si no, solo HTTP (para poder pedir el certificado).
#
# Las rutas se pueden cambiar para probarlo sin VPS (deploy/test/test-nginx.sh).
set -euo pipefail

environment=""
domain=""
demo="true"
nginx_dir="/etc/nginx"
web_root="/var/www/comgas"
acme_root="/var/www/letsencrypt"
cert_dir="/etc/letsencrypt/live"
htpasswd_file="/etc/nginx/comgas-demo.htpasswd"
http_port="80"
https_port="443"
connect_src=""
api_port=""
etc_dir="/etc/comgas"
ipv6="true"
[[ -e /proc/net/if_inet6 ]] || ipv6="false" # máquina sin IPv6: Nginx no arrancaría con [::]

usage() {
  sed -n '2,21p' "$0" | sed 's/^# \{0,1\}//'
  cat <<'EOF'
Opciones:
  --environment test|production   Entorno (obligatorio)
  --domain DOMINIO                Dominio sin www (obligatorio)
  --public                        Quita la contraseña y, en producción, el noindex
  --connect-src "URL ..."         Orígenes extra para connect-src de la CSP
                                  (la API va en el propio dominio, en /api/)
  --api-port PUERTO               Puerto local de la API (por defecto, el de
                                  <etc-dir>/api-<entorno>.env; sin él, no hay /api/)
  --nginx-dir, --web-root, --acme-root, --cert-dir, --htpasswd,
  --http-port, --https-port,
  --etc-dir                       Rutas y puertos (solo para pruebas)
  --no-ipv6                       Sin escuchar en IPv6 (se quita solo si la máquina no tiene IPv6)
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --environment) environment="$2"; shift 2 ;;
    --domain) domain="$2"; shift 2 ;;
    --public) demo="false"; shift ;;
    --connect-src) connect_src="$2"; shift 2 ;;
    --api-port) api_port="$2"; shift 2 ;;
    --etc-dir) etc_dir="$2"; shift 2 ;;
    --no-ipv6) ipv6="false"; shift ;;
    --nginx-dir) nginx_dir="$2"; shift 2 ;;
    --web-root) web_root="$2"; shift 2 ;;
    --acme-root) acme_root="$2"; shift 2 ;;
    --cert-dir) cert_dir="$2"; shift 2 ;;
    --htpasswd) htpasswd_file="$2"; shift 2 ;;
    --http-port) http_port="$2"; shift 2 ;;
    --https-port) https_port="$2"; shift 2 ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; usage >&2; exit 2 ;;
  esac
done

case "$environment" in
  test)
    server_names="test.${domain}"
    cert_name="test.${domain}"
    ;;
  production)
    server_names="www.${domain}"
    cert_name="www.${domain}"
    ;;
  *) echo "--environment debe ser test o production" >&2; exit 2 ;;
esac
if [[ ! "$domain" =~ ^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$ ]]; then
  echo "--domain no es un dominio válido: '${domain}'" >&2
  exit 2
fi
if [[ -z "$api_port" && -r "${etc_dir}/api-${environment}.env" ]]; then
  api_port="$(sed -n 's/^COMGAS_API_PORT=//p' "${etc_dir}/api-${environment}.env" | tr -d '"')"
fi
if [[ -n "$api_port" && ! "$api_port" =~ ^[0-9]+$ ]]; then
  echo "--api-port no es un puerto: '${api_port}'" >&2
  exit 2
fi

# El entorno de pruebas no debe salir nunca en los buscadores, aunque no pida contraseña.
noindex="$demo"
[[ "$environment" == "test" ]] && noindex="true"

site_file="${nginx_dir}/sites-available/comgas-${environment}.conf"
snippets_dir="${nginx_dir}/snippets"
mkdir -p "${nginx_dir}/sites-available" "${nginx_dir}/sites-enabled" "$snippets_dir"

# Política de seguridad de contenido (Diseño de la web, Otras medidas): scripts y
# estilos solo del propio dominio, conexiones solo a la web, que incluye la API en
# /api/ (y a Sentry cuando se contrate, con --connect-src), formularios solo hacia la propia web (la
# pasarela se añadirá a form-action en la fase 2).
csp="default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'${connect_src:+ ${connect_src}}; form-action 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'; manifest-src 'self'"

headers_file="${snippets_dir}/comgas-headers-${environment}.conf"
{
  echo "# Generado por configure-site.sh (${environment}). No editar a mano."
  echo "# Nginx no hereda add_header en un location que tenga los suyos: por eso"
  echo "# este fichero se incluye en cada location."
  echo "add_header Content-Security-Policy \"${csp}\" always;"
  echo "add_header Strict-Transport-Security \"max-age=31536000\" always;"
  echo "add_header X-Content-Type-Options \"nosniff\" always;"
  echo "add_header Referrer-Policy \"strict-origin-when-cross-origin\" always;"
  echo "add_header X-Frame-Options \"DENY\" always;"
  echo "add_header Permissions-Policy \"camera=(self), microphone=(), geolocation=()\" always;"
  if [[ "$noindex" == "true" ]]; then
    echo "# Demostración o pruebas: que no la indexen los buscadores."
    echo "add_header X-Robots-Tag \"noindex, nofollow, noarchive\" always;"
  fi
} >"$headers_file"

# Las rutas de la web (SPA), comunes a HTTP sin certificado y a HTTPS.
site_body() {
  cat <<EOF
    root ${web_root}/${environment}/current;
    index index.html;
    charset utf-8;
    server_tokens off;
EOF
  if [[ "$demo" == "true" ]]; then
    cat <<EOF

    # Demostración: usuario y contraseña (comgas-set-demo-password).
    auth_basic "COMGAS - demostracion";
    auth_basic_user_file ${htpasswd_file};
EOF
  fi
  cat <<EOF

    # Validación de Let's Encrypt, sin contraseña.
    location ^~ /.well-known/acme-challenge/ {
        auth_basic off;
        root ${acme_root};
        default_type text/plain;
        try_files \$uri =404;
    }

    # Ficheros con hash en el nombre: caché de un año. Sin "always", para que un 404 no
    # la lleve: el navegador lo recordaría un año aunque el fichero vuelva a estar.
    location ^~ /assets/ {
        include ${headers_file};
        add_header Cache-Control "public, max-age=31536000, immutable";
        try_files \$uri =404;
    }

$(api_location)
    # Textos: sin caché (cambian sin cambiar de nombre).
    location ^~ /locales/ {
        include ${headers_file};
        add_header Cache-Control "no-cache" always;
        try_files \$uri =404;
    }

    # El resto de rutas son de la web: si no es un fichero, index.html, sin caché.
    location / {
        include ${headers_file};
        add_header Cache-Control "no-cache" always;
        try_files \$uri \$uri/ /index.html;
    }
EOF
}

# /api/ hacia la API del entorno (sin el prefijo). Con la demostración también pide
# la contraseña: el navegador la envía sola, porque la web y la API son el mismo sitio.
# La cabecera Authorization de esa contraseña no se pasa a la API.
api_location() {
  [[ -n "$api_port" ]] || return 0
  cat <<EOF
    # API (F2-06): sin caché, y con las cabeceras de seguridad de la web.
    location ^~ /api/ {
        include ${headers_file};
        add_header Cache-Control "no-store" always;
        proxy_pass http://127.0.0.1:${api_port}/;
        proxy_http_version 1.1;
        proxy_set_header Host \$host;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto \$scheme;
        proxy_set_header Authorization "";
        proxy_read_timeout 60s;
        client_max_body_size 1m;
    }

EOF
}

# "listen" de un puerto, en IPv4 y, si hay, IPv6. HTTP/2 va en "listen" (Nginx 1.24,
# el de Ubuntu 24.04; desde 1.25 sería "http2 on").
listen() {
  local port="$1" options="${2:-}"
  echo "    listen ${port}${options};"
  [[ "$ipv6" == "true" ]] && echo "    listen [::]:${port}${options};"
  return 0
}

cert_path="${cert_dir}/${cert_name}"
has_cert="false"
if [[ -f "${cert_path}/fullchain.pem" && -f "${cert_path}/privkey.pem" ]]; then
  has_cert="true"
fi

{
  echo "# Generado por configure-site.sh (${environment}). No editar a mano:"
  echo "# vuelve a ejecutar el script (ver docs/runbook.md)."
  if [[ "$has_cert" == "true" ]]; then
    redirect_target="www.${domain}"
    [[ "$environment" == "test" ]] && redirect_target="test.${domain}"
    port_suffix=""
    [[ "$https_port" != "443" ]] && port_suffix=":${https_port}"
    extra_names=""
    [[ "$environment" == "production" ]] && extra_names=" ${domain}"
    cat <<EOF

# HTTP: solo la validación de Let's Encrypt; el resto, a HTTPS.
server {
$(listen "$http_port")
    server_name ${server_names}${extra_names};
    server_tokens off;

    location ^~ /.well-known/acme-challenge/ {
        root ${acme_root};
        default_type text/plain;
        try_files \$uri =404;
    }

    location / {
        return 301 https://${redirect_target}${port_suffix}\$request_uri;
    }
}
EOF
    if [[ "$environment" == "production" ]]; then
      cat <<EOF

# El dominio sin www redirige a www.
server {
$(listen "$https_port" " ssl http2")
    server_name ${domain};
    server_tokens off;
    ssl_certificate ${cert_path}/fullchain.pem;
    ssl_certificate_key ${cert_path}/privkey.pem;
    include ${snippets_dir}/comgas-ssl.conf;
    return 301 https://www.${domain}${port_suffix}\$request_uri;
}
EOF
    fi
    cat <<EOF

server {
$(listen "$https_port" " ssl http2")
    server_name ${server_names};
    ssl_certificate ${cert_path}/fullchain.pem;
    ssl_certificate_key ${cert_path}/privkey.pem;
    include ${snippets_dir}/comgas-ssl.conf;

$(site_body)
}
EOF
  else
    extra_names=""
    [[ "$environment" == "production" ]] && extra_names=" ${domain}"
    cat <<EOF

# Sin certificado todavía: solo HTTP, para poder pedirlo (comgas-enable-https).
server {
$(listen "$http_port")
    server_name ${server_names}${extra_names};

$(site_body)
}
EOF
  fi
} >"$site_file"

ln -sfn "../sites-available/comgas-${environment}.conf" "${nginx_dir}/sites-enabled/comgas-${environment}.conf"

echo "Nginx (${environment}): ${site_file} ($([[ "$has_cert" == "true" ]] && echo HTTPS || echo 'solo HTTP, sin certificado'); $([[ "$demo" == "true" ]] && echo 'con contraseña' || echo 'sin contraseña'), $([[ "$noindex" == "true" ]] && echo 'noindex' || echo 'indexable'); $([[ -n "$api_port" ]] && echo "/api/ hacia 127.0.0.1:${api_port}" || echo 'sin API'))."
