#!/usr/bin/env bash
# Prueba de punta a punta de la API en el VPS sin VPS (F2-06), en un contenedor con
# Ubuntu 24.04 y systemd de verdad:
#   1. provision.sh y provision-api.sh (MySQL 8.4 del repositorio oficial, servicios,
#      sudo limitado, copia diaria y Nginx con /api/)
#   2. upload-release.sh --kind api por SSH, como GitHub Actions: migra la base de
#      datos, activa la versión y la API responde, también por Nginx
#   3. una versión rota no se queda activa; vuelta atrás; copia comprobada
#   4. setup-alerts.sh: el vigilante queda programado y ve bien la API, la copia y MySQL
#
#   deploy/test/test-provision-api.sh <carpeta publicada> [imagen]
#
# <carpeta publicada> tiene api/ y worker/ (dotnet publish -r linux-x64 --self-contained,
# como en deploy.yml). Necesita docker con contenedores privilegiados (systemd) y la
# red de esta máquina: usa sus puertos 22, 80, 3306, 5081 y 5082.
# Si apt necesita un proxy con su propia CA, COMGAS_TEST_CA=<fichero .crt>.
set -euo pipefail

published="$(cd "${1:?Uso: test-provision-api.sh <carpeta publicada> [imagen]}" && pwd)"
image="${2:-ubuntu:24.04}"
repo="$(cd "$(dirname "$0")/../.." && pwd)"
domain="energycomgas.test"
name="comgas-provision-api-$$"
work="$(mktemp -d)"
docker="docker"
[[ -w /var/run/docker.sock ]] || docker="sudo docker"
[[ -x "${published}/api/Comgas.Host" && -x "${published}/worker/Comgas.Worker" ]] ||
  { echo "Faltan ${published}/api/Comgas.Host o ${published}/worker/Comgas.Worker" >&2; exit 2; }

failures=0
check() { # check <descripción> <texto esperado> <texto obtenido>
  if grep -qiF -- "$2" <<<"$3"; then echo "ok   - $1"; else
    echo "FAIL - $1 (se esperaba: $2)"; echo "$3" | tail -8 | sed 's/^/       /'; failures=$((failures + 1)); fi
}
cleanup() { $docker rm -f "$name" >/dev/null 2>&1 || true; rm -rf "$work"; }
trap cleanup EXIT

# Imagen con systemd como init: los servicios de la API son unidades de systemd.
mkdir -p "${work}/image"
ca_line=""
if [[ -n "${COMGAS_TEST_CA:-}" ]]; then
  cp "$COMGAS_TEST_CA" "${work}/image/proxy-ca.crt"
  ca_line="COPY proxy-ca.crt /usr/local/share/ca-certificates/proxy-ca.crt"
fi
cat >"${work}/image/Dockerfile" <<EOF
FROM ${image}
${ca_line}
RUN apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y -qq systemd systemd-sysv dbus ca-certificates >/dev/null \\
 && update-ca-certificates >/dev/null && apt-get clean
STOPSIGNAL SIGRTMIN+3
CMD ["/sbin/init"]
EOF
$docker build -q -t comgas-provision-api-test "${work}/image" >/dev/null

ssh-keygen -q -t ed25519 -N "" -C "despliegue-prueba" -f "${work}/deploy_key"
ssh-keygen -q -t ed25519 -N "" -C "admin-prueba" -f "${work}/admin_key"
mkdir -p "${work}/broken/api" "${work}/broken/worker"
# Una versión que arranca pero no llega a responder: tiene que volver a la anterior.
# shellcheck disable=SC2016  # $1 es del script de prueba, no de este shell.
printf '#!/bin/sh\n[ "$1" = migrate ] || [ "$1" = seed ] && exit 0\nexec sleep 600\n' >"${work}/broken/api/Comgas.Host"
printf '#!/bin/sh\nexec sleep 600\n' >"${work}/broken/worker/Comgas.Worker"
chmod 755 "${work}/broken/api/Comgas.Host" "${work}/broken/worker/Comgas.Worker"

proxy_env=()
for var in http_proxy https_proxy no_proxy HTTP_PROXY HTTPS_PROXY NO_PROXY; do
  [[ -n "${!var:-}" ]] && proxy_env+=(-e "${var}=${!var}")
done

echo "Contenedor ${image} con systemd..."
$docker run -d --name "$name" --privileged --cgroupns=host -v /sys/fs/cgroup:/sys/fs/cgroup:rw \
  --network host -v "${repo}:/repo:ro" -v "${work}:/work:ro" comgas-provision-api-test >/dev/null
run_in() { $docker exec "${proxy_env[@]}" "$name" "$@"; }
for _ in $(seq 1 30); do grep -qE 'running|degraded' <<<"$(run_in systemctl is-system-running 2>/dev/null)" && break; sleep 1; done

# apt dentro del contenedor, por el proxy si lo hay.
if [[ -n "${https_proxy:-${HTTPS_PROXY:-}}" ]]; then
  proxy="${https_proxy:-${HTTPS_PROXY:-}}"
  run_in bash -c "printf 'Acquire::http::Proxy \"%s\";\nAcquire::https::Proxy \"%s\";\n' '$proxy' '$proxy' >/etc/apt/apt.conf.d/90proxy"
  # Algunos proxies solo dejan pasar HTTPS: los repositorios de Ubuntu por https.
  run_in sed -i 's#http://#https://#g' /etc/apt/sources.list.d/ubuntu.sources
fi

echo "provision.sh y provision-api.sh (unos minutos)..."
run_in bash -c 'mkdir -p /root/.ssh && cp /work/admin_key.pub /root/.ssh/authorized_keys'
log_provision="$(run_in bash -c "/repo/deploy/server/provision.sh --domain ${domain} --deploy-key \"\$(cat /work/deploy_key.pub)\" --skip-firewall 2>&1 && \
  htpasswd -bB /etc/nginx/comgas-demo.htpasswd demo clave-de-prueba 2>&1" || true)"
check "provision.sh termina" "Siguientes pasos" "$log_provision"
log_api="$(run_in /repo/deploy/server/provision-api.sh 2>&1 || true)"
check "provision-api.sh termina" "La API no está en marcha hasta la primera versión" "$log_api"
check "provision-api.sh se puede repetir" "ya existe; no se toca" "$(run_in /repo/deploy/server/provision-api.sh 2>&1 || true)"

check "MySQL 8.4" "Ver 8.4." "$(run_in mysqld --version)"
check "MySQL solo en 127.0.0.1" "127.0.0.1" "$(run_in mysql -N -e 'SELECT @@bind_address')"
check "MySQL en UTC" "+00:00" "$(run_in mysql -N -e 'SELECT @@global.time_zone')"
check "bases de datos por entorno" "comgas_production" "$(run_in mysql -N -e 'SHOW DATABASES')"
check "configuración solo para root y comgas" "640 root comgas" "$(run_in stat -c '%a %U %G' /etc/comgas/api-test.env)"
check "pagos simulados en pruebas, una sola vez" "1" "$(run_in grep -c '^PaymentGateway__Provider=Fake$' /etc/comgas/api-test.env)"
check "producción sin pagos simulados" "0" "$(run_in grep -c PaymentGateway /etc/comgas/api-production.env || true)"
check "deploy puede activar la API con sudo" "comgas-api-release activate" "$(run_in sudo -l -U deploy)"
# sudo lo deniega con «not allowed» o, sin regla NOPASSWD, «a password is required».
deny="$(run_in runuser -u deploy -- sudo -n /bin/cat /etc/comgas/api-test.env 2>&1 || true)"
check "deploy no puede nada más con sudo" "denegado" \
  "$(grep -qE 'not allowed|password is required' <<<"$deny" && ! grep -q ConnectionStrings <<<"$deny" && echo denegado || echo "$deny")"
check "copia diaria programada" "comgas-db-backup.timer" "$(run_in systemctl list-timers --all)"
check "Nginx con /api/ de pruebas" "proxy_pass http://127.0.0.1:5081/" "$(run_in nginx -T 2>/dev/null)"

# El contenedor comparte la red del anfitrión, que puede tener ya su SSH en el 22 (en la CI
# lo tiene): el del VPS simulado escucha en otro puerto.
ssh_port="${SSH_PORT:-2222}"
run_in bash -c "ssh-keygen -A >/dev/null && install -d -m 755 /run/sshd && /usr/sbin/sshd -p ${ssh_port}"
ssh-keyscan -p "$ssh_port" 127.0.0.1 2>/dev/null >"${work}/known_hosts"
upload() { # upload <carpeta> <versión>
  "${repo}/deploy/ci/upload-release.sh" --kind api --host 127.0.0.1 --port "$ssh_port" --environment test --dist "$1" \
    --release "$2" --key "${work}/deploy_key" --known-hosts "${work}/known_hosts" 2>&1 || true
}
health() { curl -s --noproxy '*' --max-time 5 "$@"; }

out="$(upload "$published" 20261220120000-aaaaaaa)"
check "primera versión: migraciones" "migraciones de la base de datos" "$out"
check "primera versión: activa" "release=20261220120000-aaaaaaa" "$out"
check "API: /health con la base de datos" '"Healthy"' "$(health http://127.0.0.1:5081/health)"
check "API: por Nginx en /api/, con contraseña" '"Healthy"' \
  "$(health -u demo:clave-de-prueba -H "Host: test.${domain}" http://127.0.0.1/api/health)"
check "API: por Nginx sin contraseña, 401" "401" \
  "$(health -o /dev/null -w '%{http_code}' -H "Host: test.${domain}" http://127.0.0.1/api/health)"
check "API: catálogo cargado (datos de arranque)" "recarga-10kg" \
  "$(health -u demo:clave-de-prueba -H "Host: test.${domain}" http://127.0.0.1/api/products)"
check "servicios de la API y el worker en marcha" "active
active" "$(run_in systemctl is-active comgas-api@test comgas-worker@test)"
check "la API corre como comgas" "comgas" "$(run_in ps -o user= -C Comgas.Host)"
check "migraciones aplicadas" "AddContracts" "$(run_in mysql -N -e 'SELECT MigrationId FROM comgas_test.__EFMigrationsHistory')"
check "logs en /var/log/comgas" "comgas-api-" "$(run_in ls /var/log/comgas/test)"
check "producción sin tocar" "inactive" "$(run_in systemctl is-active comgas-api@production || true)"
out="$(run_in comgas-api-release create-admin test admin@comgas.example "Primer Admin" 2>&1 || true)"
check "primer administrador: enlace para la contraseña" "https://test.${domain}/reset-password?email=admin%40comgas.example&token=" "$out"
check "primer administrador: guardado como administrador" "admin@comgas.example	3" \
  "$(run_in mysql -N -e 'SELECT Email, ID_Account_Role FROM comgas_test.Users')"
check "primer administrador: sin correo en cola" "0" "$(run_in mysql -N -e 'SELECT COUNT(*) FROM comgas_test.OutboxEmails')"
check "otro administrador desde aquí, no" "already an administrator" \
  "$(run_in comgas-api-release create-admin test otra@comgas.example 2>&1 || true)"
check "deploy no puede crear administradores" "0" "$(run_in sudo -l -U deploy | grep -c create-admin || true)"
out="$(run_in comgas-api-release create-manager test perucho@comgas.example "Perucho" 2>&1 || true)"
check "gestor: enlace para la contraseña" "https://test.${domain}/reset-password?email=perucho%40comgas.example&token=" "$out"
check "gestor: guardado como gestor" "perucho@comgas.example	2" \
  "$(run_in mysql -N -e 'SELECT Email, ID_Account_Role FROM comgas_test.Users')"
check "un administrador no se convierte en gestor" "not a manager waiting" \
  "$(run_in comgas-api-release create-manager test admin@comgas.example 2>&1 || true)"
check "deploy no puede crear gestores" "0" "$(run_in sudo -l -U deploy | grep -c create-manager || true)"
run_in mysql -e "INSERT INTO comgas_test.Users (ID_User, Email, Is_Email_Confirmed, Full_Name, ID_Account_Role,
  Is_Two_Factor_Enabled, Language_Code, Is_Active, Failed_Login_Attempts, Row_Version, Created_At, Deleted)
  VALUES (UUID_TO_BIN(UUID()), 'cliente@comgas.example', 0, 'Cliente', 1, 0, 'es', 1, 0, 0, NOW(6), 0)"
check "cliente: correo confirmado a mano" "Correo confirmado." \
  "$(run_in comgas-api-release confirm-email test cliente@comgas.example 2>&1 || true)"
check "cliente: queda confirmado" "1" \
  "$(run_in mysql -N -e "SELECT Is_Email_Confirmed FROM comgas_test.Users WHERE Email = 'cliente@comgas.example'")"
check "cliente: confirmar dos veces no cambia nada" "ya estaba confirmado" \
  "$(run_in comgas-api-release confirm-email test cliente@comgas.example 2>&1 || true)"
check "solo se confirman clientes" "no active customer" \
  "$(run_in comgas-api-release confirm-email test perucho@comgas.example 2>&1 || true)"
check "deploy no puede confirmar correos" "0" "$(run_in sudo -l -U deploy | grep -c confirm-email || true)"
run_in mysql -e "UPDATE comgas_test.Users SET Is_Two_Factor_Enabled = 1, Two_Factor_Secret = 'x',
  Two_Factor_Last_Step = 1 WHERE Email = 'perucho@comgas.example'"
check "doble factor quitado a mano" "Doble factor desactivado." \
  "$(run_in comgas-api-release disable-two-factor test perucho@comgas.example 2>&1 || true)"
check "doble factor: queda sin clave" "0	NULL" \
  "$(run_in mysql -N -e "SELECT Is_Two_Factor_Enabled, IFNULL(Two_Factor_Secret, 'NULL') FROM comgas_test.Users WHERE Email = 'perucho@comgas.example'")"
check "doble factor: quitarlo dos veces no cambia nada" "no tenía el doble factor" \
  "$(run_in comgas-api-release disable-two-factor test perucho@comgas.example 2>&1 || true)"
check "deploy no puede quitar el doble factor" "0" "$(run_in sudo -l -U deploy | grep -c disable-two-factor || true)"
check "correo del personal cambiado a mano" "Correo cambiado." \
  "$(run_in comgas-api-release change-email test perucho@comgas.example gestor@comgas.example 2>&1 || true)"
check "correo del personal: queda el nuevo" "1" \
  "$(run_in mysql -N -e "SELECT COUNT(*) FROM comgas_test.Users WHERE Email = 'gestor@comgas.example'")"
check "correo del personal: uno en uso, no" "already belongs" \
  "$(run_in comgas-api-release change-email test gestor@comgas.example cliente@comgas.example 2>&1 || true)"
check "correo de un cliente cambiado a mano" "confirm-email" \
  "$(run_in comgas-api-release change-email test cliente@comgas.example clienta@comgas.example 2>&1 || true)"
check "correo de un cliente: queda sin confirmar" "0" \
  "$(run_in mysql -N -e "SELECT Is_Email_Confirmed FROM comgas_test.Users WHERE Email = 'clienta@comgas.example'")"
run_in comgas-api-release change-email test clienta@comgas.example cliente@comgas.example >/dev/null 2>&1 || true
run_in comgas-api-release confirm-email test cliente@comgas.example >/dev/null 2>&1 || true
check "deploy no puede cambiar correos" "0" "$(run_in sudo -l -U deploy | grep -c change-email || true)"
check "pedidos de ejemplo: creados" "Pedidos de ejemplo creados: 16." \
  "$(run_in comgas-api-release create-sample-orders test 2>&1 || true)"
check "pedidos de ejemplo: borrados" "Pedidos de ejemplo borrados: 16." \
  "$(run_in comgas-api-release delete-sample-orders test 2>&1 || true)"
check "pedidos de ejemplo: no queda ninguno" "0	0" \
  "$(run_in mysql -N -e 'SELECT (SELECT COUNT(*) FROM comgas_test.Orders), (SELECT COUNT(*) FROM comgas_test.Contracts)')"
check "pedidos de ejemplo: con el correo de un cliente sin contrato, no" "no customer with that email" \
  "$(run_in comgas-api-release create-sample-orders test cliente@comgas.example 2>&1 || true)"
check "pedidos de ejemplo: nunca en producción" "solo existen en test" \
  "$(run_in comgas-api-release create-sample-orders production 2>&1 || true)"
check "pedidos de prueba: se borran" "Pedidos de prueba borrados: 0." \
  "$(run_in comgas-api-release delete-test-orders test 2>&1 || true)"
check "deploy no puede borrar pedidos de prueba" "0" "$(run_in sudo -l -U deploy | grep -c test-orders || true)"
check "deploy no puede crear pedidos de ejemplo" "0" "$(run_in sudo -l -U deploy | grep -c sample-orders || true)"

out="$(upload "$published" 20261220130000-bbbbbbb)"
check "segunda versión: activa" "release=20261220130000-bbbbbbb" "$out"
out="$(upload "${work}/broken" 20261220140000-ccccccc)"
check "versión rota: no responde y vuelve atrás" "vuelta a 20261220130000-bbbbbbb" "$out"
check "versión rota: la anterior sigue activa" "20261220130000-bbbbbbb" "$(run_in comgas-api-release current test)"
check "versión rota: la API responde" '"Healthy"' "$(health http://127.0.0.1:5081/health)"
check "vuelta atrás por SSH con sudo" "activa 20261220120000-aaaaaaa" \
  "$(ssh -p "$ssh_port" -o BatchMode=yes -o UserKnownHostsFile="${work}/known_hosts" -o IdentitiesOnly=yes -i "${work}/deploy_key" \
    deploy@127.0.0.1 sudo -n /usr/local/sbin/comgas-api-release rollback test 2>&1 || true)"
check "tras volver atrás, la API responde" '"Healthy"' "$(health http://127.0.0.1:5081/health)"

out="$(run_in systemctl start comgas-db-backup.service 2>&1; run_in journalctl -u comgas-db-backup --no-pager -o cat 2>&1)"
check "copia de pruebas comprobada" "test: copia comprobada" "$out"
check "copia de producción (aún vacía) también" "production: copia comprobada" "$out"
check "copias solo para root" "600" "$(run_in bash -c 'stat -c %a /var/backups/comgas/test-*.sql.gz | head -1')"

# Avisos. Aquí no hay servidor de correo: la instalación tiene que decirlo.
out="$(run_in /repo/deploy/server/setup-alerts.sh --to avisos@comgas.example 2>&1 || true)"
check "avisos: dice que el correo de prueba no ha salido" "el correo de prueba no ha salido" "$out"
check "avisos: vigilante programado" "comgas-health-check.timer" "$(run_in systemctl list-timers --all)"
check "avisos: configuración solo para root" "600 root" "$(run_in stat -c '%a %U' /etc/comgas/alerts.env)"
check "avisos: repetirlo conserva el correo" "ALERT_EMAILS=avisos@comgas.example" \
  "$(run_in bash -c '/repo/deploy/server/setup-alerts.sh >/dev/null 2>&1; cat /etc/comgas/alerts.env')"
check "avisos: un correo no válido, no" "indica a quién avisar" \
  "$(run_in /repo/deploy/server/setup-alerts.sh --to 'no es un correo' 2>&1 || true)"
check "avisos: producción sin versión, nada que vigilar" "nada que vigilar" \
  "$(run_in journalctl -u comgas-health-check --no-pager -o cat 2>&1)"
run_in bash -c "echo '127.0.0.1 test.${domain}' >>/etc/hosts"
watch_test() { # el vigilante sobre pruebas, que aquí está en HTTP
  run_in env COMGAS_ALERT_ENVIRONMENT=test COMGAS_ALERT_RETRY_WAIT=1 COMGAS_ALERT_DISK_LIMIT=101 \
    "COMGAS_ALERT_WEB_URL=http://test.${domain}" comgas-health-check 2>&1 || true
}
check "avisos: con todo en marcha, todo bien" "test: todo bien" "$(watch_test)"
run_in systemctl stop comgas-worker@test
check "avisos: ve el worker parado" "no se ha podido enviar el aviso (worker)" "$(watch_test)"
run_in systemctl start comgas-worker@test

if [[ $failures -gt 0 ]]; then
  echo "--- journalctl de la API ---"
  run_in journalctl -u comgas-api@test --no-pager -n 30 -o cat || true
  echo "API en el servidor: ${failures} pruebas fallan"
  exit 1
fi
echo "API en el servidor: todas las pruebas pasan"
