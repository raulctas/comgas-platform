#!/usr/bin/env bash
# Pide los certificados de Let's Encrypt de la web y pasa Nginx a HTTPS (F1-18).
#
#   sudo comgas-enable-https --email admin@energycomgas.com --agree-tos [--staging]
#
# Certificados: test.<dominio> (pruebas) y www.<dominio> + <dominio> (producción).
# Antes, los registros DNS tienen que apuntar ya a este VPS. Se renuevan solos
# (certbot.timer) y Nginx se recarga tras cada renovación.
# --agree-tos: aceptas las condiciones de Let's Encrypt (https://letsencrypt.org/repository/).
# --staging: certificados de prueba de Let's Encrypt, para ensayar sin gastar el
# límite de peticiones.
set -euo pipefail

email=""
agree="false"
staging=()
only=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --email) email="$2"; shift 2 ;;
    --agree-tos) agree="true"; shift ;;
    --staging) staging=(--staging); shift ;;
    --only) only="$2"; shift 2 ;; # test o production
    -h | --help) sed -n '2,13p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; exit 2 ;;
  esac
done

[[ $EUID -eq 0 ]] || { echo "Ejecútalo como root (sudo)" >&2; exit 1; }
[[ -n "$email" ]] || { echo "Falta --email (para los avisos de caducidad)" >&2; exit 2; }
[[ "$agree" == "true" ]] || { echo "Falta --agree-tos (condiciones de Let's Encrypt)" >&2; exit 2; }
# shellcheck disable=SC1091
source /etc/comgas/site.env
domain="${COMGAS_DOMAIN:?Falta COMGAS_DOMAIN en /etc/comgas/site.env: ejecuta antes provision.sh}"

reconfigure() { # reconfigure <entorno>: conserva si el sitio ya es público (sin contraseña)
  local site="/etc/nginx/sites-available/comgas-$1.conf" extra=()
  if [[ -f "$site" ]] && ! grep -q "auth_basic_user_file" "$site"; then extra=(--public); fi
  comgas-configure-site --environment "$1" --domain "$domain" "${extra[@]}"
}

request() { # request <nombre del certificado> <dominios...>
  local name="$1"; shift
  local args=()
  for d in "$@"; do args+=(-d "$d"); done
  certbot certonly --webroot -w /var/www/letsencrypt --cert-name "$name" "${args[@]}" \
    --email "$email" --agree-tos --no-eff-email --non-interactive --keep-until-expiring "${staging[@]}"
}

if [[ -z "$only" || "$only" == "test" ]]; then
  request "test.${domain}" "test.${domain}"
  reconfigure test
fi
if [[ -z "$only" || "$only" == "production" ]]; then
  request "www.${domain}" "www.${domain}" "${domain}"
  reconfigure production
fi

nginx -t
systemctl reload nginx
echo "HTTPS activo. Comprueba: curl -I https://test.${domain}"
