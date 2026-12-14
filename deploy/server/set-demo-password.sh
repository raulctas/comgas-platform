#!/usr/bin/env bash
# Usuario y contraseña de la demostración (Nginx), mientras la web no sea pública.
#
#   sudo comgas-set-demo-password <usuario>       # pide la contraseña dos veces
#   sudo comgas-set-demo-password --delete <usuario>
#
# Un fichero para pruebas y producción. La contraseña no aparece en la línea de
# órdenes ni en el historial. Para el lanzamiento, quita la contraseña con
# "comgas-configure-site ... --public" (docs/runbook.md).
set -euo pipefail

file="/etc/nginx/comgas-demo.htpasswd"
[[ $EUID -eq 0 ]] || { echo "Ejecútalo como root (sudo)" >&2; exit 1; }

if [[ "${1:-}" == "--delete" ]]; then
  htpasswd -D "$file" "${2:?Falta el usuario}"
else
  user="${1:?Uso: comgas-set-demo-password <usuario>}"
  [[ "$user" =~ ^[A-Za-z0-9._-]{3,32}$ ]] || { echo "Usuario no válido (3-32 letras, números, . _ -)" >&2; exit 2; }
  create=(); [[ -f "$file" ]] || create=(-c)
  htpasswd "${create[@]}" -B "$file" "$user"
fi
chown root:www-data "$file"
chmod 640 "$file"
nginx -t 2>/dev/null && { systemctl reload nginx 2>/dev/null || true; }
echo "Usuarios de la demostración: $(cut -d: -f1 "$file" | paste -sd, -)"
