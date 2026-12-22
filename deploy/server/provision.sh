#!/usr/bin/env bash
# Prepara el VPS de Comgas (F1-18). Se ejecuta una vez, como root, en un Ubuntu
# 24.04 LTS recién instalado; se puede repetir sin romper nada.
#
#   sudo ./provision.sh --domain energycomgas.com --deploy-key "ssh-ed25519 AAAA... github-actions"
#
# Qué deja hecho:
#   - Sistema actualizado y actualizaciones de seguridad automáticas.
#   - Usuario "deploy" sin root ni sudo, con la clave de GitHub Actions.
#   - SSH solo con clave (sin contraseñas; root solo con clave).
#   - Cortafuegos con 22, 80 y 443, y fail2ban para SSH y la contraseña de Nginx.
#   - Nginx con los sitios de pruebas (test.) y producción (www.), en HTTP hasta
#     tener los certificados (comgas-enable-https).
#   - Carpetas /var/www/comgas/{test,production}/releases y la herramienta
#     comgas-release para activar versiones y volver atrás.
#
# Antes: entra al VPS con tu clave SSH (no con contraseña); el script se niega a
# quitar las contraseñas de SSH si root no tiene ninguna clave autorizada.
# Después: DNS, contraseña de la demostración y HTTPS (docs/runbook.md).
set -euo pipefail

domain=""
deploy_key=""
deploy_user="deploy"
web_root="/var/www/comgas"
acme_root="/var/www/letsencrypt"
skip_firewall="false"
here="$(cd "$(dirname "$0")" && pwd)"

usage() { sed -n '2,24p' "$0" | sed 's/^# \{0,1\}//'; }

while [[ $# -gt 0 ]]; do
  case "$1" in
    --domain) domain="$2"; shift 2 ;;
    --deploy-key) deploy_key="$2"; shift 2 ;;
    --deploy-user) deploy_user="$2"; shift 2 ;;
    # Solo para probar el script en un contenedor sin cortafuegos.
    --skip-firewall) skip_firewall="true"; shift ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; usage >&2; exit 2 ;;
  esac
done

step() { printf '\n==> %s\n' "$*"; }
fail() { echo "ERROR: $*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || fail "ejecútalo como root (sudo)"
[[ -n "$domain" ]] || fail "falta --domain"
[[ "$deploy_key" =~ ^(ssh-ed25519|ecdsa-sha2-nistp256|ssh-rsa)\ [A-Za-z0-9+/=]+(\ .*)?$ ]] ||
  fail "--deploy-key debe ser una clave pública SSH (ssh-ed25519 AAAA...)"
# shellcheck disable=SC1091
source /etc/os-release
[[ "${ID:-}" == "ubuntu" ]] || fail "pensado para Ubuntu (aquí: ${PRETTY_NAME:-desconocido})"

# ¿Hay systemd? (no en un contenedor de pruebas)
has_systemd() { [[ -d /run/systemd/system ]]; }
service_do() { # service_do <acción> <servicio>
  if has_systemd; then systemctl "$1" "$2"; else echo "   (sin systemd: no se hace '$1 $2')"; fi
}

step "Paquetes del sistema"
export DEBIAN_FRONTEND=noninteractive
apt-get update -q
apt-get -y -q -o Dpkg::Options::=--force-confold upgrade
apt-get -y -q install --no-install-recommends \
  nginx certbot ufw fail2ban python3-systemd unattended-upgrades apache2-utils rsync curl ca-certificates openssh-server

step "Actualizaciones de seguridad automáticas"
cat >/etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
APT::Periodic::AutocleanInterval "7";
EOF

step "Usuario de despliegue '${deploy_user}' (sin root ni sudo)"
if ! id "$deploy_user" >/dev/null 2>&1; then
  adduser --disabled-password --gecos "Despliegue de Comgas" "$deploy_user"
fi
deploy_home="$(getent passwd "$deploy_user" | cut -d: -f6)"
install -d -m 700 -o "$deploy_user" -g "$deploy_user" "${deploy_home}/.ssh"
touch "${deploy_home}/.ssh/authorized_keys"
grep -qxF "$deploy_key" "${deploy_home}/.ssh/authorized_keys" || echo "$deploy_key" >>"${deploy_home}/.ssh/authorized_keys"
chown "$deploy_user:$deploy_user" "${deploy_home}/.ssh/authorized_keys"
chmod 600 "${deploy_home}/.ssh/authorized_keys"
if grep -qw sudo <<<"$(id -nG "$deploy_user")"; then
  fail "'${deploy_user}' está en el grupo sudo y no debe estarlo"
fi

step "SSH solo con clave"
root_keys="/root/.ssh/authorized_keys"
if [[ -s "$root_keys" ]] || [[ -n "$(find /home -path '*/.ssh/authorized_keys' -size +0 -not -path "${deploy_home}/*" 2>/dev/null)" ]]; then
  cat >/etc/ssh/sshd_config.d/99-comgas.conf <<'EOF'
# Comgas (provision.sh): solo con clave.
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
PermitEmptyPasswords no
X11Forwarding no
MaxAuthTries 4
LoginGraceTime 30
EOF
  install -d -m 755 -o root -g root /run/sshd
  sshd -t || fail "la configuración de SSH no es válida"
  service_do try-reload-or-restart ssh  # con ssh.socket el servicio puede no estar activo
else
  echo "   AVISO: ni root ni ningún otro usuario tiene una clave SSH autorizada."
  echo "   No se quitan las contraseñas para que no te quedes fuera. Añade tu clave"
  echo "   (ssh-copy-id root@<ip>) y vuelve a ejecutar este script."
fi

step "Cortafuegos (22, 80 y 443)"
if [[ "$skip_firewall" == "true" ]]; then
  echo "   (omitido: --skip-firewall)"
else
  ufw default deny incoming
  ufw default allow outgoing
  ufw allow OpenSSH
  ufw allow 80/tcp
  ufw allow 443/tcp
  ufw --force enable
fi

step "fail2ban (SSH y contraseña de Nginx)"
cat >/etc/fail2ban/jail.d/comgas.conf <<'EOF'
# Comgas (provision.sh)
[DEFAULT]
bantime = 1h
findtime = 10m
maxretry = 5
backend = systemd

[sshd]
enabled = true

[nginx-http-auth]
enabled = true
backend = auto
logpath = /var/log/nginx/error.log
EOF
fail2ban-client -t >/dev/null || fail "la configuración de fail2ban no es válida"
service_do enable fail2ban
service_do restart fail2ban

step "Carpetas de la web"
install -d -m 755 "$acme_root"
for environment in test production; do
  install -d -m 755 -o "$deploy_user" -g "$deploy_user" "${web_root}/${environment}" "${web_root}/${environment}/releases"
done
chown "$deploy_user:$deploy_user" "$web_root"

step "Herramientas de Comgas"
install -m 755 "${here}/comgas-release" /usr/local/bin/comgas-release
install -m 755 "${here}/configure-site.sh" /usr/local/sbin/comgas-configure-site
install -m 755 "${here}/enable-https.sh" /usr/local/sbin/comgas-enable-https
install -m 755 "${here}/set-demo-password.sh" /usr/local/sbin/comgas-set-demo-password
install -d /etc/comgas
echo "COMGAS_DOMAIN=${domain}" >/etc/comgas/site.env

step "Nginx"
install -m 644 "${here}/../nginx/comgas-ssl.conf" /etc/nginx/snippets/comgas-ssl.conf
install -m 644 "${here}/../nginx/comgas-gzip.conf" /etc/nginx/conf.d/comgas-gzip.conf
sed -i 's/^\(\s*\)# *server_tokens off;/\1server_tokens off;/' /etc/nginx/nginx.conf
rm -f /etc/nginx/sites-enabled/default
# Hasta que haya contraseña, la demostración responde 401 a todo.
[[ -f /etc/nginx/comgas-demo.htpasswd ]] || install -m 640 -o root -g www-data /dev/null /etc/nginx/comgas-demo.htpasswd
for environment in test production; do
  site="/etc/nginx/sites-available/comgas-${environment}.conf"
  extra=()
  # Al repetirlo, respeta un sitio que ya no pide contraseña.
  if [[ -f "$site" ]] && ! grep -q "auth_basic_user_file" "$site"; then extra=(--public); fi
  /usr/local/sbin/comgas-configure-site --environment "$environment" --domain "$domain" "${extra[@]}"
done
# Página mientras no haya ninguna versión desplegada.
for environment in test production; do
  if [[ ! -e "${web_root}/${environment}/current" ]]; then
    placeholder="${web_root}/${environment}/releases/00000000000000-0000000"
    install -d -o "$deploy_user" -g "$deploy_user" "$placeholder"
    printf '<!doctype html><html lang="es"><meta charset="utf-8"><title>COMGAS</title><p>Web en preparación.</p></html>\n' >"${placeholder}/index.html"
    chown "$deploy_user:$deploy_user" "${placeholder}/index.html"
    runuser -u "$deploy_user" -- env COMGAS_WEB_ROOT="$web_root" /usr/local/bin/comgas-release activate "$environment" 00000000000000-0000000
  fi
done
nginx -t
service_do enable nginx
service_do reload-or-restart nginx

step "Renovación de certificados"
install -d /etc/letsencrypt/renewal-hooks/deploy
cat >/etc/letsencrypt/renewal-hooks/deploy/reload-nginx.sh <<'EOF'
#!/bin/sh
# Comgas (provision.sh): Nginx usa el certificado renovado.
systemctl reload nginx
EOF
chmod 755 /etc/letsencrypt/renewal-hooks/deploy/reload-nginx.sh
service_do enable certbot.timer

step "Listo"
cat <<EOF
Siguientes pasos (docs/runbook.md):
  1. DNS: registros A de test.${domain}, www.${domain} y ${domain} a la IP de este VPS.
  2. Contraseña de la demostración:  sudo comgas-set-demo-password <usuario>
  3. HTTPS:                          sudo comgas-enable-https --email <correo> --agree-tos
  4. En GitHub, los datos del VPS para el despliegue automático.
EOF
