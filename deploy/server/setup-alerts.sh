#!/usr/bin/env bash
# Instala los avisos de caídas y copias (F2-37) en un VPS ya preparado. No reinicia nada
# de la web. Se puede repetir: lo que no se indique se conserva.
#
#   sudo deploy/server/setup-alerts.sh --to <correo>[,<correo>] [--heartbeat-url <dirección>]
#
#   --to             A quién se avisa. Mejor un correo que no sea del dominio: si falla el
#                    del dominio, el aviso no llegaría.
#   --heartbeat-url  Dirección a la que llamar en cada revisión (Healthchecks.io u otro). Si
#                    deja de recibir llamadas, ese servicio avisa. "" para quitarla.
#
# Deja instalado comgas-health-check con su temporizador, y manda un correo de prueba.
set -euo pipefail
umask 022

etc="/etc/comgas"
here="$(cd "$(dirname "$0")" && pwd)"
file="${etc}/alerts.env"
usage() { sed -n '2,14p' "$0" | sed 's/^# \{0,1\}//'; }
fail() { echo "ERROR: $*" >&2; exit 1; }

to="$(sed -n 's/^ALERT_EMAILS=//p' "$file" 2>/dev/null || true)"
heartbeat_url="$(sed -n 's/^HEARTBEAT_URL=//p' "$file" 2>/dev/null || true)"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --to) to="${2:?Falta el correo}"; shift 2 ;;
    --heartbeat-url) heartbeat_url="${2-}"; shift; if [[ $# -gt 0 ]]; then shift; fi ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; usage >&2; exit 2 ;;
  esac
done

[[ $EUID -eq 0 ]] || fail "ejecútalo como root (sudo)"
[[ -f "${etc}/api-production.env" ]] || fail "falta ${etc}/api-production.env: ejecuta antes provision-api.sh"
address='[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}'
[[ "$to" =~ ^${address}(,${address})*$ ]] || fail "indica a quién avisar: --to <correo>[,<correo>]"
[[ -z "$heartbeat_url" || "$heartbeat_url" =~ ^https?://[^[:space:]\"\']+$ ]] || fail "--heartbeat-url no es una dirección válida"

# Quien tenga la dirección del servicio externo puede hacer creer que todo va bien: solo root.
umask 077
cat >"$file" <<CONFIG
# Avisos de caídas y copias (setup-alerts.sh). Los usa comgas-health-check.
ALERT_EMAILS=${to}
HEARTBEAT_URL=${heartbeat_url}
CONFIG
chmod 600 "$file"
umask 022

install -m 755 "${here}/comgas-health-check" /usr/local/sbin/comgas-health-check
cat >/etc/systemd/system/comgas-health-check.service <<'UNIT'
# Comgas (setup-alerts.sh): vigila producción y avisa por correo.
[Unit]
Description=Vigilante de Comgas
After=network-online.target
Wants=network-online.target

[Service]
Type=oneshot
ExecStart=/usr/local/sbin/comgas-health-check
TimeoutStartSec=10min
UNIT
cat >/etc/systemd/system/comgas-health-check.timer <<'UNIT'
# Comgas (setup-alerts.sh): cada 5 minutos; al arrancar, espera a que todo esté en marcha.
[Unit]
Description=Vigilante de Comgas, cada 5 minutos

[Timer]
OnBootSec=5min
OnUnitInactiveSec=5min
AccuracySec=30s

[Install]
WantedBy=timers.target
UNIT
systemctl daemon-reload
systemctl enable --now comgas-health-check.timer
# El temporizador cuenta desde la última vez que terminó: hace falta una primera.
systemctl start comgas-health-check.service ||
  echo "AVISO: la primera revisión ha fallado. Mira: journalctl -u comgas-health-check -n 20" >&2

/usr/local/sbin/comgas-health-check --test ||
  fail "los avisos están instalados, pero el correo de prueba no ha salido"
[[ -n "$heartbeat_url" ]] ||
  echo "Falta el servicio externo: sin él, nadie avisa si se apaga el VPS (--heartbeat-url, docs/runbook.md)."
echo "Avisos instalados. Última revisión: journalctl -u comgas-health-check -n 5"
