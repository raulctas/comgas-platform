#!/usr/bin/env bash
# Prepara el VPS para la API y el worker de Comgas (F2-06). Se ejecuta como root
# después de provision.sh, una vez; se puede repetir sin romper nada y sin cambiar
# contraseñas ni configuración ya creadas.
#
#   sudo ./provision-api.sh
#
# Qué deja hecho:
#   - MySQL 8.4 LTS del repositorio oficial de MySQL, solo en 127.0.0.1.
#   - Por entorno (test y production): base de datos comgas_<entorno>, su usuario
#     con una contraseña aleatoria, y /etc/comgas/api-<entorno>.env con la
#     configuración de la API (solo root y el usuario comgas pueden leerlo).
#   - Usuario de sistema "comgas", que ejecuta la API y el worker.
#   - Servicios systemd comgas-api@<entorno> y comgas-worker@<entorno>, que
#     ejecutan la versión activa de /srv/comgas/api/<entorno>/current.
#   - comgas-api-release, que el usuario deploy puede lanzar con sudo (y nada más)
#     para migrar la base de datos y activar una versión.
#   - Copia diaria comprobada de las bases de datos (comgas-db-backup.timer).
#   - Nginx: /api/ de cada entorno hacia su API (test 5081, production 5082).
#
# Después: el despliegue de GitHub Actions sube la primera versión de la API
# (docs/runbook.md).
set -euo pipefail
umask 022  # los ficheros de configuración no deben quedar escribibles por todos

deploy_user="deploy"
service_user="comgas"
api_root="/srv/comgas/api"
etc="/etc/comgas"
here="$(cd "$(dirname "$0")" && pwd)"
skip_mysql_repo="false"

usage() { sed -n '2,21p' "$0" | sed 's/^# \{0,1\}//'; }

while [[ $# -gt 0 ]]; do
  case "$1" in
    --deploy-user) deploy_user="$2"; shift 2 ;;
    # Solo para las pruebas sin red hacia repo.mysql.com: MySQL ya instalado.
    --skip-mysql-repo) skip_mysql_repo="true"; shift ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; usage >&2; exit 2 ;;
  esac
done

step() { printf '\n==> %s\n' "$*"; }
fail() { echo "ERROR: $*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || fail "ejecútalo como root (sudo)"
[[ -f "${etc}/site.env" ]] || fail "falta ${etc}/site.env: ejecuta antes provision.sh"
id "$deploy_user" >/dev/null 2>&1 || fail "no existe el usuario '${deploy_user}': ejecuta antes provision.sh"
# shellcheck disable=SC1091
source "${etc}/site.env"
domain="${COMGAS_DOMAIN:?Falta COMGAS_DOMAIN en ${etc}/site.env}"
# shellcheck disable=SC1091
source /etc/os-release

has_systemd() { [[ -d /run/systemd/system ]]; }
service_do() { # service_do <acción> <servicio...>
  if has_systemd; then systemctl "$@"; else echo "   (sin systemd: no se hace '$*')"; fi
}
port_of() { case "$1" in test) echo 5081 ;; production) echo 5082 ;; esac; }
host_of() { case "$1" in test) echo "test.${domain}" ;; production) echo "www.${domain}" ;; esac; }

export DEBIAN_FRONTEND=noninteractive

step "Lo que necesitan la API y el worker"
# Se publican con su propio .NET (self-contained): solo hacen falta estas bibliotecas.
# tzdata: la hora de Cuba (BusinessTime).
apt-get update -q
apt-get -y -q install --no-install-recommends ca-certificates tzdata libicu74 libssl3t64 zlib1g curl sudo

step "MySQL 8.4 LTS (repositorio oficial)"
if [[ "$skip_mysql_repo" == "true" ]]; then
  echo "   (omitido: --skip-mysql-repo)"
else
  apt-get -y -q install --no-install-recommends gnupg
  install -d -m 755 /etc/apt/keyrings
  # Clave de MySQL Release Engineering (la de 2023, con la caducidad renovada hasta 2027 en el fichero
  # de 2025; si vuelve a caducar, apt lo dice con EXPKEYSIG). Se comprueba la huella antes de confiar en ella.
  mysql_key_fingerprint="BCA43417C3B485DD128EC6D4B7B3B788A8D3785C"
  key_tmp="$(mktemp)"
  curl -fsSL https://repo.mysql.com/RPM-GPG-KEY-mysql-2025 -o "$key_tmp"
  if ! grep -q "^fpr:::::::::${mysql_key_fingerprint}:" < <(gpg --show-keys --with-colons "$key_tmp"); then
    rm -f "$key_tmp"
    fail "la clave de repo.mysql.com no tiene la huella esperada (${mysql_key_fingerprint})"
  fi
  gpg --dearmor <"$key_tmp" >/etc/apt/keyrings/mysql.gpg
  rm -f "$key_tmp"
  chmod 644 /etc/apt/keyrings/mysql.gpg
  echo "deb [signed-by=/etc/apt/keyrings/mysql.gpg] https://repo.mysql.com/apt/ubuntu ${VERSION_CODENAME} mysql-8.4-lts" \
    >/etc/apt/sources.list.d/mysql.list
  # Los paquetes de MySQL, siempre del repositorio oficial (no la 8.0 de Ubuntu).
  cat >/etc/apt/preferences.d/mysql <<'EOF'
Package: mysql-* libmysql*
Pin: origin repo.mysql.com
Pin-Priority: 1001
EOF
  # Sin contraseña de root: root entra por el socket (auth_socket), solo desde el propio VPS.
  echo "mysql-community-server mysql-community-server/root-pass password " | debconf-set-selections
  echo "mysql-community-server mysql-community-server/re-root-pass password " | debconf-set-selections
  apt-get update -q
  apt-get -y -q install mysql-server
fi
mysql_version="$(mysqld --version 2>/dev/null || true)"
[[ "$mysql_version" == *" 8.4."* ]] || fail "se esperaba MySQL 8.4 y hay: ${mysql_version:-ninguno}"
echo "   ${mysql_version}"

install -d -m 755 /etc/mysql/mysql.conf.d
cat >/etc/mysql/mysql.conf.d/comgas.cnf <<'EOF'
# Comgas (provision-api.sh)
[mysqld]
# Solo desde el propio VPS: la API y el worker se conectan por 127.0.0.1.
bind-address = 127.0.0.1
mysqlx = OFF
character-set-server = utf8mb4
collation-server = utf8mb4_0900_ai_ci
default-time-zone = '+00:00'
# Para un VPS de 4 GB con la API, el worker y Nginx.
innodb_buffer_pool_size = 512M
max_connections = 100
EOF
# Con el repositorio oficial, /etc/mysql/my.cnf incluye mysql.conf.d/.
grep -qs '!includedir /etc/mysql/mysql.conf.d/' /etc/mysql/my.cnf ||
  echo '!includedir /etc/mysql/mysql.conf.d/' >>/etc/mysql/my.cnf
service_do enable mysql
service_do restart mysql
for _ in $(seq 1 30); do mysqladmin ping --silent 2>/dev/null && break; sleep 2; done
mysqladmin ping --silent || fail "MySQL no responde"

step "Usuario de sistema '${service_user}'"
if ! id "$service_user" >/dev/null 2>&1; then
  adduser --system --group --no-create-home --home /nonexistent --shell /usr/sbin/nologin "$service_user"
fi

step "Bases de datos y configuración por entorno"
restart_test_api=no
for environment in test production; do
  env_file="${etc}/api-${environment}.env"
  database="comgas_${environment}"
  if [[ ! -f "$env_file" ]]; then
    # 48 caracteres hexadecimales. (Con tr </dev/urandom | head, pipefail cortaría el script.)
    password="$(od -An -tx1 -N24 /dev/urandom | tr -d ' \n')"
    umask 027
    cat >"$env_file" <<EOF
# Configuración de la API y el worker de Comgas (${environment}). La creó provision-api.sh
# y no la vuelve a escribir: se puede editar, y después
#   sudo systemctl restart comgas-api@${environment} comgas-worker@${environment}
ASPNETCORE_ENVIRONMENT=Production
DOTNET_ENVIRONMENT=Production
COMGAS_API_PORT=$(port_of "$environment")
ASPNETCORE_URLS="http://127.0.0.1:$(port_of "$environment")"
ConnectionStrings__Comgas="Server=127.0.0.1;Port=3306;Database=${database};User=${database};Password=${password}"
Emails__WebUrl="https://$(host_of "$environment")"
# Correo saliente: pendiente de contratar (F2-32). Hasta entonces no hay servidor SMTP y los
# avisos que se generen fallan y se quedan en la tabla de correos, para reintentarlos después.
# Al contratarlo: Smtp__Host, Smtp__Port=587, Smtp__EnableSsl=true, Smtp__UserName y Smtp__Password.
Smtp__Host=localhost
Smtp__Port=25
Smtp__EnableSsl=false
EOF
    umask 022
    chown root:"$service_user" "$env_file"
    chmod 640 "$env_file"
    mysql -e "CREATE USER IF NOT EXISTS '${database}'@'127.0.0.1' IDENTIFIED BY '${password}'"
    mysql -e "ALTER USER '${database}'@'127.0.0.1' IDENTIFIED BY '${password}'"
    echo "   ${environment}: creada ${env_file}"
  else
    echo "   ${environment}: ${env_file} ya existe; no se toca"
  fi
  # Pagos simulados, solo en pruebas: se compra sin cobrar nada. La API los rechaza con la base
  # de datos de producción, salvo a la cuenta de prueba (docs/runbook.md). Para quitarlos: PaymentGateway__Provider= (vacío) y reiniciar.
  if [[ "$environment" == test ]] && ! grep -q '^PaymentGateway__Provider=' "$env_file"; then
    echo 'PaymentGateway__Provider=Fake' >>"$env_file"
    echo "   ${environment}: pagos simulados activados"
    restart_test_api=yes
  fi
  mysql -e "CREATE DATABASE IF NOT EXISTS \`${database}\` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci"
  mysql -e "GRANT ALL PRIVILEGES ON \`${database}\`.* TO '${database}'@'127.0.0.1'"

  install -d -m 755 -o "$deploy_user" -g "$deploy_user" "${api_root}/${environment}" "${api_root}/${environment}/releases"
  install -d -m 700 -o "$service_user" -g "$service_user" "/var/lib/comgas/${environment}" "/var/lib/comgas/${environment}/keys"
  install -d -m 750 -o "$service_user" -g "$service_user" "/var/log/comgas/${environment}"
done
install -d -m 755 /srv/comgas
chown "$deploy_user:$deploy_user" "$api_root"

step "Servicios systemd de la API y el worker"
cat >/etc/systemd/system/comgas-api@.service <<EOF
# Comgas (provision-api.sh): API del entorno %i.
[Unit]
Description=Comgas API (%i)
After=network-online.target mysql.service
Wants=network-online.target
Requires=mysql.service
ConditionPathExists=${api_root}/%i/current/api/Comgas.Host

[Service]
Type=simple
User=${service_user}
Group=${service_user}
EnvironmentFile=${etc}/api-%i.env
Environment=DataProtection__KeysPath=/var/lib/comgas/%i/keys
Environment=Serilog__WriteTo__1__Args__path=/var/log/comgas/%i/comgas-api-.log
Environment=DOTNET_CLI_TELEMETRY_OPTOUT=1
WorkingDirectory=${api_root}/%i/current/api
ExecStart=${api_root}/%i/current/api/Comgas.Host
Restart=always
RestartSec=5
TimeoutStopSec=30
KillSignal=SIGINT
# Endurecimiento: solo puede escribir sus claves y sus logs.
NoNewPrivileges=true
PrivateTmp=true
PrivateDevices=true
ProtectSystem=strict
ProtectHome=true
ProtectKernelTunables=true
ProtectKernelModules=true
ProtectControlGroups=true
RestrictSUIDSGID=true
LockPersonality=true
ReadWritePaths=/var/lib/comgas/%i /var/log/comgas/%i

[Install]
WantedBy=multi-user.target
EOF
sed -e 's/Comgas API (%i)/Comgas worker (%i)/' \
  -e 's/API del entorno %i/worker del entorno %i/' \
  -e 's#current/api/Comgas.Host#current/worker/Comgas.Worker#g' \
  -e 's#WorkingDirectory=\(.*\)/current/api#WorkingDirectory=\1/current/worker#' \
  -e 's#comgas-api-.log#comgas-worker-.log#' \
  /etc/systemd/system/comgas-api@.service >/etc/systemd/system/comgas-worker@.service
service_do daemon-reload
for environment in test production; do
  service_do enable "comgas-api@${environment}.service" "comgas-worker@${environment}.service"
done

if [[ "$restart_test_api" == yes ]]; then
  # Si la API de pruebas ya está en marcha, para que lea su configuración nueva.
  service_do try-restart comgas-api@test
fi

step "Herramientas de la API"
install -m 755 "${here}/comgas-api-release" /usr/local/sbin/comgas-api-release
install -m 755 "${here}/comgas-db-backup" /usr/local/sbin/comgas-db-backup
# deploy puede activar y volver atrás una versión de la API, y nada más.
sudoers_tmp="$(mktemp)"
cat >"$sudoers_tmp" <<EOF
# Comgas (provision-api.sh): el despliegue activa versiones de la API.
${deploy_user} ALL=(root) NOPASSWD: /usr/local/sbin/comgas-api-release activate *, /usr/local/sbin/comgas-api-release rollback *, /usr/local/sbin/comgas-api-release list *, /usr/local/sbin/comgas-api-release current *
EOF
visudo -cf "$sudoers_tmp" >/dev/null || { rm -f "$sudoers_tmp"; fail "la regla de sudo no es válida"; }
install -m 440 "$sudoers_tmp" /etc/sudoers.d/comgas-api
rm -f "$sudoers_tmp"

step "Copia diaria de las bases de datos"
cat >/etc/systemd/system/comgas-db-backup.service <<'EOF'
# Comgas (provision-api.sh): copia comprobada de las bases de datos.
[Unit]
Description=Copia comprobada de las bases de datos de Comgas
After=mysql.service
Requires=mysql.service

[Service]
Type=oneshot
ExecStart=/usr/local/sbin/comgas-db-backup
EOF
cat >/etc/systemd/system/comgas-db-backup.timer <<'EOF'
# Comgas (provision-api.sh): cada día a las 07:30 UTC (03:30 en Cuba, sin tráfico).
[Unit]
Description=Copia diaria de las bases de datos de Comgas

[Timer]
OnCalendar=*-*-* 07:30:00 UTC
Persistent=true
RandomizedDelaySec=10m

[Install]
WantedBy=timers.target
EOF
service_do daemon-reload
service_do enable --now comgas-db-backup.timer

step "Nginx: /api/ hacia la API de cada entorno"
for environment in test production; do
  site="/etc/nginx/sites-available/comgas-${environment}.conf"
  extra=()
  # Respeta un sitio ya publicado (sin contraseña).
  if [[ -f "$site" ]] && ! grep -q "auth_basic_user_file" "$site"; then extra=(--public); fi
  /usr/local/sbin/comgas-configure-site --environment "$environment" --domain "$domain" "${extra[@]}"
done
nginx -t
service_do reload-or-restart nginx

step "Listo"
cat <<EOF
La API no está en marcha hasta la primera versión. Siguientes pasos (docs/runbook.md):
  1. Despliegue desde GitHub Actions (sube la API, migra la base de datos y la activa).
  2. Comprueba: curl -s http://127.0.0.1:5081/health
EOF
