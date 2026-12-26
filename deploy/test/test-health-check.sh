#!/usr/bin/env bash
# Pruebas de comgas-health-check en una carpeta temporal (sin servidor): la web, el correo,
# MySQL y systemd son de mentira. Necesita python3, curl y openssl.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
cleanup() { [[ -z "${fake_pid:-}" ]] || kill "$fake_pid" 2>/dev/null || true; rm -rf "$work"; }
trap cleanup EXIT

failures=0
check() { # check <descripción> <esperado> <obtenido>
  if [[ "$2" == "$3" ]]; then echo "ok   - $1"; else
    echo "FAIL - $1: esperaba '$2', obtuvo '$3'"; failures=$((failures + 1)); fi
}

# Web y servidor de correo de mentira. En ${work}/web hay un fichero por respuesta y en
# ${work}/mails, un fichero por correo recibido (con los destinatarios y la contraseña).
cat >"${work}/fake.py" <<'PY'
import base64, http.server, os, socketserver, sys, threading
work = sys.argv[1]
class Web(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        with open(f"{work}/hits", "a") as hits: hits.write(self.path + "\n")
        name = f"{work}/web" + self.path.replace("/", "_")
        body = open(name).read() if os.path.exists(name) else None
        self.send_response(200 if body is not None else 502); self.end_headers()
        self.wfile.write((body or "error").encode())
    def log_message(self, *args): pass
class Smtp(socketserver.StreamRequestHandler):
    def say(self, text): self.wfile.write((text + "\r\n").encode())
    def handle(self):
        if os.path.exists(f"{work}/smtp-down"): return self.say("421 fuera de servicio")
        self.say("220 prueba"); lines = []
        while line := self.rfile.readline().decode().strip():
            command = line.split()[0].upper()
            if command == "EHLO": self.say("250-prueba"); self.say("250 AUTH PLAIN")
            elif command == "AUTH":
                secret = line.split()[2] if len(line.split()) > 2 else (self.say("334 "), self.rfile.readline().decode().strip())[1]
                lines.append("AUTH " + base64.b64decode(secret).decode().replace("\0", "|")); self.say("235 ok")
            elif command == "DATA":
                self.say("354 sigue"); headers, body, in_body = [], "", False
                while (data := self.rfile.readline().decode().rstrip("\r\n")) != ".":
                    if in_body: body += data
                    elif data == "": in_body = True
                    else: headers.append(data)
                subject = next(h for h in headers if h.startswith("Subject"))
                lines.append("SUBJECT " + base64.b64decode(subject.split("?")[3]).decode())
                lines.append(base64.b64decode(body).decode())
                number = len(os.listdir(f"{work}/mails")) + 1
                open(f"{work}/mails/{number}", "w").write("\n".join(headers + lines)); self.say("250 ok")
            elif command == "QUIT": self.say("221 adios"); return
            else: lines.append(line); self.say("250 ok")
class Server(socketserver.ThreadingTCPServer): allow_reuse_address = daemon_threads = True
web, smtp = Server(("127.0.0.1", 0), Web), Server(("127.0.0.1", 0), Smtp)
threading.Thread(target=web.serve_forever, daemon=True).start()
open(f"{work}/ports", "w").write(f"{web.server_address[1]} {smtp.server_address[1]}\n")
smtp.serve_forever()
PY
mkdir -p "${work}"/{bin,etc,mails,state,backups,certs/localhost,api/production/current}
python3 "${work}/fake.py" "$work" &
fake_pid=$!
for _ in $(seq 1 50); do [[ -s "${work}/ports" ]] && break; sleep 0.1; done
read -r web_port smtp_port <"${work}/ports"

# systemctl: lo que haya en ${work}/stopped está parado o ha fallado. mysql: ${work}/counts.
cat >"${work}/bin/systemctl" <<EOS
#!/bin/sh
case "\$1" in
  is-active) ! grep -qs "\$3" "${work}/stopped" ;;
  is-failed) grep -qs "\$3" "${work}/stopped" ;;
esac
EOS
printf '#!/bin/sh\ncat "%s/counts" 2>/dev/null\n' "$work" >"${work}/bin/mysql"
chmod 755 "${work}"/bin/*
cat >"${work}/etc/api-production.env" <<EOS
COMGAS_API_PORT=${web_port}
Emails__WebUrl="http://localhost:${web_port}"
Emails__FromAddress=pedidos@example.com
Smtp__Host=127.0.0.1
Smtp__Port=${smtp_port}
Smtp__EnableSsl=false
Smtp__UserName=pedidos@example.com
Smtp__Password='cl"a\\ve \$x'
EOS
printf 'ALERT_EMAILS=uno@example.com,dos@example.com\nHEARTBEAT_URL=http://127.0.0.1:%s/ping\n' "$web_port" >"${work}/etc/alerts.env"

export PATH="${work}/bin:${PATH}" COMGAS_ETC="${work}/etc" COMGAS_ALERT_STATE="${work}/state" COMGAS_BACKUP_DIR="${work}/backups" \
  COMGAS_API_ROOT="${work}/api" COMGAS_CERT_DIR="${work}/certs" COMGAS_ALERT_DISK_LIMIT=101 COMGAS_ALERT_RETRY_WAIT=0
all_good() {
  rm -f "${work}/stopped" "${work}/smtp-down" "${work}"/backups/*
  echo '<html>' >"${work}/web_"
  echo '{"status":"Healthy"}' | tee "${work}/web_health" >"${work}/web_api_health"
  echo ok >"${work}/web_ping"
  printf '0\t0\n' >"${work}/counts"
  touch "${work}/backups/production-20261226-073000.sql.gz"
  openssl req -x509 -newkey rsa:2048 -nodes -keyout /dev/null -subj /CN=localhost -days 60 -out "${work}/certs/localhost/fullchain.pem" 2>/dev/null
}
run() { local r=0; "${here}/../server/comgas-health-check" "$@" >"${work}/out" 2>&1 || r=$?; echo "$r"; }
mails() { find "${work}/mails" -type f | wc -l; }
last_mail() { cat "${work}/mails/$(mails)"; }
says() { if grep -qF -- "$1" <<<"$(last_mail)"; then echo sí; else echo no; fi; }
pings() { grep -c '^/ping$' "${work}/hits" 2>/dev/null || true; }
problems() { tail -n 1 "${work}/out" | sed 's/^comgas-health-check: //'; }

all_good
check "todo bien: sin avisos" "0|0|production: todo bien" "$(run)|$(mails)|$(problems)"
check "todo bien: llama al servicio externo" "1" "$(pings)"

check "correo de prueba" "0|1" "$(run --test)|$(mails)"
check "correo de prueba: a los dos destinatarios" "sí|sí" "$(says 'RCPT TO:<uno@example.com>')|$(says 'RCPT TO:<dos@example.com>')"
# shellcheck disable=SC2016  # La contraseña lleva un $ de verdad.
check "la contraseña llega entera, con comillas y barras" "sí" "$(says '|pedidos@example.com|cl"a\ve $x')"

rm "${work}/web_health" "${work}/web_api_health"
check "API caída: avisa" "0|2|production: api" "$(run)|$(mails)|$(problems)"
check "API caída: asunto y texto" "sí|sí" "$(says 'SUBJECT Aviso: hay un problema en la web')|$(says 'La API no responde')"
check "sigue caída: no repite el correo" "0|2" "$(run)|$(mails)"
sed -i "1s/.*/$(($(date +%s) - 86401))/" "${work}/state/production"
check "24 horas después: lo repite" "0|3" "$(run)|$(mails)"
echo comgas-worker@production >"${work}/stopped"
check "un problema más: avisa otra vez" "0|4|sí" "$(run)|$(mails)|$(says 'hay 2 problemas')"
all_good
check "resuelto: lo dice" "0|5|sí" "$(run)|$(mails)|$(says 'SUBJECT Resuelto')"
check "resuelto: una sola vez" "0|5" "$(run)|$(mails)"

rm "${work}/web_api_health"; run >/dev/null
check "la web no llega a la API" "production: web-api" "$(problems)"
all_good; rm "${work}/web_"; run >/dev/null
check "web caída" "production: web" "$(problems)"
all_good; echo comgas-db-backup.service >"${work}/stopped"; run >/dev/null
check "copia fallida" "production: backup" "$(problems)"
all_good; touch -d '27 hours ago' "${work}"/backups/*; run >/dev/null
check "copia antigua" "production: backup" "$(problems)"
all_good; rm "${work}"/backups/*; run >/dev/null
check "sin copias" "production: backup" "$(problems)"
all_good; printf '3\t1\n' >"${work}/counts"; run >/dev/null
check "correos fallidos y atascados" "production: mail-failed mail-stuck|sí" "$(problems)|$(says 'últimas 24 horas: 3.')"
all_good; rm "${work}/counts"; run >/dev/null
check "la base de datos no se deja consultar" "production: database" "$(problems)"
all_good; openssl req -x509 -newkey rsa:2048 -nodes -keyout /dev/null -subj /CN=localhost -days 5 -out "${work}/certs/localhost/fullchain.pem" 2>/dev/null; run >/dev/null
check "certificado a punto de caducar" "production: certificate" "$(problems)"
all_good; COMGAS_ALERT_DISK_LIMIT=0 run >/dev/null
check "disco lleno" "production: disk" "$(problems)"

all_good; run >/dev/null; before="$(mails)|$(pings)"
rm "${work}/web_health"; touch "${work}/smtp-down"
check "sin correo: falla y no llama al servicio externo" "1|${before}" "$(run)|$(mails)|$(pings)"
rm "${work}/smtp-down"
check "vuelve el correo: el aviso no se ha perdido" "0|sí" "$(run)|$(says 'La API no responde')"
all_good; run >/dev/null; rm "${work}/web_ping"
check "servicio externo caído: no es un problema de la web" "0|production: todo bien" "$(run)|$(problems)"

mv "${work}/api/production/current" "${work}/api/production/otra"
check "sin versión publicada: no vigila" "0" "$(run)"
rm "${work}/etc/alerts.env"
check "sin destinatarios: falla" "1" "$(run)"

if [[ $failures -gt 0 ]]; then echo "Avisos: ${failures} pruebas fallan"; exit 1; fi
echo "Avisos: todas las pruebas pasan"
