#!/usr/bin/env bash
# Relanza un despliegue que no llegó a conectar con el VPS. La usa
# .github/workflows/deploy-retry.yml. Solo relanza si:
#   - lo único que falló es el paso «Conectar con el VPS»: aún no se había tocado nada;
#   - quedan intentos (COMGAS_DEPLOY_ATTEMPTS, 3 en total);
#   - no hay un despliegue más nuevo: relanzar uno viejo pondría una versión anterior.
#
# Variables: GITHUB_REPOSITORY, RUN_ID, RUN_ATTEMPT y GH_TOKEN (actions: write).
set -euo pipefail

connect_step="Conectar con el VPS"
max_attempts="${COMGAS_DEPLOY_ATTEMPTS:-3}"
runs="repos/${GITHUB_REPOSITORY}/actions"

skip() { echo "::notice::No se relanza: $*"; exit 0; }

failed="$(gh api "${runs}/runs/${RUN_ID}/attempts/${RUN_ATTEMPT}/jobs?per_page=100" \
  --jq '[.jobs[].steps[]? | select(.conclusion == "failure") | .name] | unique | join("|")')"
[[ "$failed" == "$connect_step" ]] || skip "el fallo no es de conexión (${failed:-sin pasos fallidos})."
((RUN_ATTEMPT < max_attempts)) || skip "ya van ${RUN_ATTEMPT} intentos. Revisa el VPS (docs/runbook.md)."

newest="$(gh api "${runs}/workflows/deploy.yml/runs?per_page=1" --jq '.workflow_runs[0].id')"
[[ "$newest" == "$RUN_ID" ]] || skip "hay un despliegue más nuevo (${newest})."

gh api -X POST "${runs}/runs/${RUN_ID}/rerun-failed-jobs" >/dev/null
echo "::notice::El VPS no respondió: despliegue relanzado (intento $((RUN_ATTEMPT + 1)) de ${max_attempts})."
