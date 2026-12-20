# Runbook: servidor y despliegue de la web

Cómo preparar el VPS, publicar la web y volver atrás. Tareas F1-18 (preparar el VPS)
y F1-19 (despliegue automático). Todo lo de este documento está probado sin VPS
(apartado [Pruebas sin VPS](#pruebas-sin-vps)).

## Cómo es

|                      | Pruebas                                           | Producción                                            |
| -------------------- | ------------------------------------------------- | ----------------------------------------------------- |
| Dirección            | `https://test.<dominio>`                          | `https://www.<dominio>` (`<dominio>` redirige aquí)   |
| Cuándo se actualiza  | Cada cambio en `main` que pasa la CI              | Al crear una etiqueta `vX.Y.Z`, con aprobación manual |
| Carpeta en el VPS    | `/var/www/comgas/test`                            | `/var/www/comgas/production`                          |
| Hasta el lanzamiento | Usuario y contraseña, y `noindex` para buscadores | Igual                                                 |

- **Un VPS** con Ubuntu 24.04 y Nginx. La web es estática: no hay Node en el servidor.
- **Versiones**: cada despliegue es una carpeta `releases/<AAAAMMDDhhmmss>-<commit>`, y el
  enlace `current` apunta a la activa. Cambiar de versión es cambiar el enlace, de forma
  atómica. Se guardan las 5 últimas.
- **Usuarios**: `deploy` sube versiones y solo puede escribir en `/var/www/comgas`, sin
  `sudo`. La administración se hace con tu usuario o con root, siempre con clave SSH.
- **Seguridad**: SSH solo con clave, cortafuegos (22, 80, 443), fail2ban, actualizaciones
  de seguridad automáticas, HTTPS de Let's Encrypt con renovación automática, y cabeceras
  estrictas (CSP, HSTS, `nosniff`, `X-Frame-Options`).

Ficheros:

| Fichero                              | Qué hace                                                                             |
| ------------------------------------ | ------------------------------------------------------------------------------------ |
| `deploy/server/provision.sh`         | Prepara un VPS recién entregado. Se ejecuta una vez y se puede repetir.              |
| `deploy/server/configure-site.sh`    | Escribe la configuración de Nginx de un entorno. En el VPS: `comgas-configure-site`. |
| `deploy/server/enable-https.sh`      | Pide los certificados y pasa a HTTPS. En el VPS: `comgas-enable-https`.              |
| `deploy/server/set-demo-password.sh` | Usuario y contraseña de la demostración. En el VPS: `comgas-set-demo-password`.      |
| `deploy/server/comgas-release`       | Activa una versión, vuelve atrás y lista las versiones.                              |
| `deploy/ci/upload-release.sh`        | Sube una versión por SSH y la activa (la usa GitHub Actions).                        |
| `.github/workflows/deploy.yml`       | Despliegue automático y manual.                                                      |
| `.github/workflows/deploy-ci.yml`    | Prueba todo lo anterior en cada pull request.                                        |

## 1. Antes de empezar

- El VPS con Ubuntu 24.04, su IP y acceso de root **con clave SSH**. En el panel de
  Dinahosting, añade tu clave pública al crear el VPS. Si solo te dan una contraseña de
  root, entra una vez con ella y copia tu clave con `ssh-copy-id root@<IP>`.
- El dominio, con acceso a su zona DNS.
- Una clave SSH **solo para el despliegue**. Créala en tu equipo y no la uses para nada más:

  ```bash
  ssh-keygen -t ed25519 -C "comgas-github-actions" -f comgas_deploy
  ```

  `comgas_deploy.pub` va al VPS (paso 2) y `comgas_deploy` (la privada) a GitHub (paso 6).
  Después, borra la privada de tu equipo o guárdala en tu gestor de contraseñas.

## 2. Preparar el VPS

Copia la carpeta `deploy/` al VPS y ejecuta la provisión como root:

```bash
scp -r deploy root@<IP>:/root/comgas-deploy
ssh root@<IP>
cd /root/comgas-deploy/server
./provision.sh --domain energycomgas.com --deploy-key "$(cat ../comgas_deploy.pub)"
```

Si no copiaste `comgas_deploy.pub` junto a `deploy/`, pega la clave entre comillas en
lugar de `$(cat ...)`.

Qué hace, en orden: actualiza el sistema; instala Nginx, certbot, ufw y fail2ban; activa
las actualizaciones de seguridad automáticas; crea el usuario `deploy` con la clave;
desactiva el acceso SSH con contraseña (solo si root u otro usuario ya entra con clave,
para no dejarte fuera); abre los puertos 22, 80 y 443; crea las carpetas de la web;
configura Nginx para los dos entornos con una página provisional; y deja programada la
renovación de los certificados.

Comprueba antes de cerrar la sesión, **desde otra terminal**, que sigues entrando con tu
clave: `ssh root@<IP>`.

## 3. DNS

En la zona del dominio, tres registros `A` con la IP del VPS, y `AAAA` con la IPv6 si
el VPS tiene:

| Nombre           | Tipo | Valor      |
| ---------------- | ---- | ---------- |
| `@` (el dominio) | A    | IP del VPS |
| `www`            | A    | IP del VPS |
| `test`           | A    | IP del VPS |

Comprueba con `dig +short test.energycomgas.com` que ya responde con la IP, antes del paso 5.

## 4. Contraseña de la demostración

Hasta el lanzamiento, las dos webs piden usuario y contraseña. Así el cliente puede
revisarlas y los buscadores no las indexan.

```bash
sudo comgas-set-demo-password cliente     # pide la contraseña dos veces
sudo comgas-set-demo-password --delete cliente
```

Puede haber varios usuarios. La contraseña no aparece en la línea de órdenes ni en el
historial. Pásala al cliente por un canal distinto del que uses para enviarle la dirección.

## 5. HTTPS

Con el DNS ya apuntando al VPS:

```bash
sudo comgas-enable-https --email admin@energycomgas.com --agree-tos
```

`--agree-tos` significa que aceptas las [condiciones de Let's Encrypt](https://letsencrypt.org/repository/).
Para ensayar sin gastar el límite de peticiones de Let's Encrypt, añade `--staging`. Esos
certificados no son válidos para los navegadores: vuelve a ejecutar la orden sin
`--staging` cuando funcione.

Desde ese momento, HTTP redirige a HTTPS y el dominio sin `www` redirige a `www`. Los
certificados se renuevan solos y Nginx se recarga tras cada renovación. Para comprobar
la renovación: `sudo certbot renew --dry-run`.

## 6. GitHub

En el repositorio, en **Settings → Environments**, crea dos entornos:

- `test`, sin reglas.
- `production`, con **Required reviewers** (las personas que aprueban cada paso a
  producción) y, en **Deployment branches and tags**, solo la rama `main` (para volver
  atrás a mano) y las etiquetas `v*.*.*`.

En **Settings → Secrets and variables → Actions**:

| Tipo     | Nombre               | Valor                                                                      |
| -------- | -------------------- | -------------------------------------------------------------------------- |
| Variable | `DEPLOY_HOST`        | IP del VPS. **Mientras esté vacía, el despliegue no hace nada.**           |
| Variable | `DEPLOY_DOMAIN`      | `energycomgas.com`                                                         |
| Variable | `DEPLOY_KNOWN_HOSTS` | Huella del VPS (ver abajo)                                                 |
| Variable | `DEPLOY_PORT`        | Opcional; por defecto 22                                                   |
| Variable | `DEMO_USER`          | Opcional: usuario de la demostración, para comprobar la web tras desplegar |
| Secreto  | `DEPLOY_SSH_KEY`     | El contenido de `comgas_deploy` (la clave privada)                         |
| Secreto  | `DEMO_PASSWORD`      | Opcional: contraseña de `DEMO_USER`                                        |

La huella evita que el despliegue hable con un servidor que se haga pasar por el VPS:

```bash
ssh-keyscan -t ed25519 <IP>
```

Compara la huella con la del VPS, entrando por SSH:
`ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`. Si coinciden, pega la línea completa de
`ssh-keyscan` en `DEPLOY_KNOWN_HOSTS`.

## 7. Desplegar

**Pruebas**: automático. Cada merge a `main` pasa la CI («Web (CI)») y, si todo va
bien, el flujo «Despliegue» lo sube a `test.<dominio>`. El enlace aparece en la ejecución
y en la página principal del repositorio, en **Deployments**.

**Producción**: con una etiqueta sobre un commit de `main`:

```bash
git checkout main && git pull
git tag -a v0.1.0 -m "Primera versión para el cliente"
git push origin v0.1.0
```

El flujo espera la aprobación de un revisor del entorno `production` y después publica
en `www.<dominio>`. Solo se despliegan commits que estén en `main`.

**A mano**: **Actions → Despliegue → Run workflow**, con el entorno y la acción
`desplegar`.

Cada despliegue hace `yarn test` y `yarn build`, sube la versión a una carpeta
temporal, la mueve a `releases/` cuando está completa, cambia el enlace y comprueba que
la web responde.

## 8. Volver atrás

Desde GitHub: **Actions → Despliegue → Run workflow**, con el entorno y la acción
`volver-atras`. La versión activa vuelve a la anterior al instante.

Desde el VPS:

```bash
comgas-release list test          # versiones; * es la activa
sudo -u deploy comgas-release rollback production
sudo -u deploy comgas-release activate production 20261214120000-abc1234
```

La versión retirada se guarda como `releases/.retirada-<versión>`. Así, la siguiente
vuelta atrás no la vuelve a activar por error.

## 9. Lanzamiento

Cuando el cliente dé el visto bueno, quita la contraseña y el `noindex` de producción:

```bash
sudo comgas-configure-site --environment production --domain energycomgas.com --public
sudo nginx -t && sudo systemctl reload nginx
```

El entorno de pruebas sigue con contraseña. Cuando exista la API (fase 2), añade su
dirección a la CSP con `--connect-src https://api.energycomgas.com`.

## Problemas frecuentes

| Síntoma                            | Qué mirar                                                                   |
| ---------------------------------- | --------------------------------------------------------------------------- |
| El despliegue falla en «Clave SSH» | Faltan `DEPLOY_SSH_KEY` o `DEPLOY_KNOWN_HOSTS`.                             |
| `Connection timed out` al subir    | Corte de red (ya se reintenta 3 veces). Si sigue: `journalctl -u ssh`.      |
| `Host key verification failed`     | El VPS se reinstaló o la huella no es la suya: repite el paso de la huella. |
| `Permission denied (publickey)`    | La clave pública no está en `/home/deploy/.ssh/authorized_keys`.            |
| La web da 502/500                  | `sudo nginx -t` y `sudo tail -50 /var/log/nginx/error.log`.                 |
| El certificado no se emite         | DNS: `dig +short test.<dominio>`. Puerto 80 abierto: `sudo ufw status`.     |
| Una IP está bloqueada              | `sudo fail2ban-client status sshd`, y `sudo fail2ban-client unban <IP>`.    |

## Pruebas sin VPS

El flujo «Despliegue (CI)» las ejecuta en cada pull request que toca `deploy/`, la web
o los flujos de despliegue. En local, con Linux, Docker y Nginx:

```bash
deploy/test/test-release.sh                              # versiones y vuelta atrás
deploy/test/test-upload-retry.sh                         # reintentos de la subida si se corta la red
deploy/test/test-nginx.sh Comgas.Front/dist              # Nginx real: cabeceras, caché, contraseña, HTTPS
deploy/test/test-provision.sh Comgas.Front/dist          # VPS simulado: Ubuntu 24.04 limpio en Docker,
                                                         # provisión, subida por SSH y vuelta atrás
```

Para ejecutar las pruebas de extremo a extremo detrás de Nginx, con HTTPS, contraseña y
la CSP estricta:

```bash
KEEP_RUNNING=1 deploy/test/test-nginx.sh Comgas.Front/dist
source "$(cat deploy/test/.nginx-prefix)/credentials"
cd Comgas.Front
E2E_BASE_URL=https://test.comgas-demo.test:18443 E2E_USER=demo E2E_PASSWORD="$E2E_PASSWORD" \
  E2E_HOST_RULES="MAP *.comgas-demo.test 127.0.0.1" yarn e2e
```
