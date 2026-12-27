#!/usr/bin/env bash
# Pruebas de retry-deploy.sh, sin GitHub: un gh falso con las respuestas de la API.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "${work}/bin"

# Aplica con jq el --jq que le pasan a la respuesta que toque; apunta los POST.
cat >"${work}/bin/gh" <<'EOF'
#!/usr/bin/env bash
if [[ "$2" == "-X" ]]; then echo "$3 $4" >>"${WORK}/posts.log"; exit 0; fi
case "$2" in
  */attempts/*/jobs*) jq -r "$4" "${WORK}/jobs.json" ;;
  */workflows/deploy.yml/runs*) echo "{\"workflow_runs\":[{\"id\":${NEWEST}}]}" | jq -r "$4" ;;
  *) echo "gh falso: $2" >&2; exit 1 ;;
esac
EOF
chmod +x "${work}/bin/gh"

failures=0
# check <nombre> <relanzamientos esperados> <paso que falló> <intento> [despliegue más nuevo]
check() {
  local posts
  : >"${work}/posts.log"
  jq -n --arg step "$3" '{jobs: [{steps: [{name: "Checkout", conclusion: "success"}]}, {steps: null},
    {steps: [{name: $step, conclusion: "failure"}, {name: "Subir", conclusion: "skipped"}]}]}' >"${work}/jobs.json"
  env PATH="${work}/bin:${PATH}" WORK="$work" NEWEST="${5:-7}" GITHUB_REPOSITORY=o/r RUN_ID=7 RUN_ATTEMPT="$4" \
    "${here}/../ci/retry-deploy.sh" >"${work}/out.log"
  posts="$(grep -c '^POST repos/o/r/actions/runs/7/rerun-failed-jobs$' "${work}/posts.log" || true)"
  if [[ "$posts" == "$2" ]]; then
    echo "ok   - $1"
  else
    echo "FAIL - $1: esperaba $2 relanzamientos, hubo ${posts}"
    failures=$((failures + 1))
  fi
}

check "no conectó: se relanza" 1 "Conectar con el VPS" 1
check "tampoco a la segunda: se relanza otra vez" 1 "Conectar con el VPS" 2
check "al tercer intento se rinde" 0 "Conectar con el VPS" 3
check "otro fallo no se relanza" 0 "Subir y activar la API" 1
check "con un despliegue más nuevo no se relanza" 0 "Conectar con el VPS" 1 8

# El flujo busca el paso por su nombre: tiene que existir.
if ! grep -q -- '- name: Conectar con el VPS$' "${here}/../../.github/workflows/deploy.yml"; then
  echo "FAIL - deploy.yml no tiene el paso «Conectar con el VPS»"
  failures=$((failures + 1))
fi

((failures == 0)) || { echo "${failures} prueba(s) fallida(s)"; exit 1; }
echo "Todas las pruebas del reintento del despliegue pasan"
