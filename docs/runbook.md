# Runbook: servidor y despliegue de la web

Cómo preparar el VPS, publicar la web y la API, y volver atrás. Tareas F1-18 (preparar
el VPS), F1-19 (despliegue automático) y F2-06 (la API en el VPS, apartado
[10](#10-la-api-en-el-vps)). Todo lo de este documento está probado sin VPS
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
| `deploy/server/provision-api.sh`     | Prepara la API: MySQL 8.4, servicios, copias diarias. Una vez, se puede repetir.     |
| `deploy/server/comgas-api-release`   | Activa una versión de la API (con migraciones) y vuelve atrás.                       |
| `deploy/server/comgas-db-backup`     | Copia diaria de la base de datos, comprobada restaurándola.                          |
| `deploy/server/setup-alerts.sh`      | Instala los avisos de caídas y copias. Se puede repetir.                             |
| `deploy/server/comgas-health-check`  | Revisa producción cada 5 minutos y avisa por correo.                                 |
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

Para quitar la contraseña solo en pruebas (la web y la API quedan abiertas a cualquiera que
tenga la dirección, pero con `noindex`):

```bash
sudo comgas-configure-site --environment test --domain energycomgas.com --public
sudo nginx -t && sudo systemctl reload nginx
```

Para volver a ponerla, lo mismo sin `--public`. Producción no cambia.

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

**Si no conecta**: a veces el VPS no responde a alguna máquina de GitHub. Cuando falla el paso
«Conectar con el VPS», el flujo «Reintento del despliegue» lo relanza desde otra máquina, hasta
tres intentos en total. No lo hace si el fallo es otro ni si ya hay un despliegue más nuevo.
En producción, GitHub vuelve a pedir la aprobación.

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

El `noindex` solo lo pone Nginx: la web no lleva ninguno, y su `robots.txt` deja pasar a los
buscadores salvo a `/account` y `/api/`. Para comprobarlo, esto no debe devolver nada:

```bash
curl -sI https://www.energycomgas.com/ | grep -i x-robots-tag
```

El entorno de pruebas no cambia con esto (apartado 4). La API va en el mismo dominio (`/api/`), así
que la CSP no necesita ningún cambio.

## 10. La API en el VPS

Desde la fase 2 el VPS también tiene la API y su base de datos. Hasta que se active, el
despliegue sigue siendo solo de la web.

|                | Pruebas                                 | Producción                                          |
| -------------- | --------------------------------------- | --------------------------------------------------- |
| Dirección      | `https://test.<dominio>/api/`           | `https://www.<dominio>/api/`                        |
| Base de datos  | `comgas_test`                           | `comgas_production`                                 |
| Servicios      | `comgas-api@test`, `comgas-worker@test` | `comgas-api@production`, `comgas-worker@production` |
| Puerto interno | 5081 (solo 127.0.0.1)                   | 5082 (solo 127.0.0.1)                               |
| Configuración  | `/etc/comgas/api-test.env`              | `/etc/comgas/api-production.env`                    |
| Versiones      | `/srv/comgas/api/test/releases`         | `/srv/comgas/api/production/releases`               |

- **Sin .NET en el servidor**: la API y el worker se publican autocontenidos para Linux.
- **MySQL 8.4 LTS** del repositorio oficial de MySQL, solo en `127.0.0.1`, en UTC. Cada
  entorno tiene su base de datos y su usuario, con contraseña aleatoria guardada solo en
  su fichero `.env` (lectura para root y el usuario de servicio `comgas`).
- **Nginx** pasa `/api/` a la API quitando el prefijo, con la misma contraseña de la
  demostración que la web. La cabecera `Authorization` de esa contraseña no llega a la API.
- **`deploy`** solo puede ejecutar `comgas-api-release` con `sudo`, nada más.
- **Correo**: producción envía con el buzón `pedidos@<dominio>` de Dinahosting (`Smtp__*` y
  `Emails__*` en su `.env`, por el puerto 587). Si se cambia la contraseña del buzón, hay que
  cambiarla ahí y reiniciar los dos servicios. Pruebas no envía: sus avisos se quedan en la
  base de datos.

### Preparar el VPS (una vez)

Como root, con el repositorio actualizado en el VPS:

```bash
cd /root/comgas-platform && git pull
deploy/server/provision.sh --domain energycomgas.com --deploy-key "$(cat /root/comgas_deploy.pub)"
deploy/server/provision-api.sh
```

`provision.sh` se repite para instalar las mejoras de la web y no cambia nada de lo que ya
funciona. `provision-api.sh` instala MySQL y los servicios, y vuelve a escribir la
configuración de Nginx con `/api/` (conserva la contraseña y el modo público). Los dos se
pueden repetir: los `.env` que ya existen no se tocan.

Después, en GitHub, crea la variable del repositorio **`DEPLOY_API`** con el valor `true`
(Settings → Secrets and variables → Actions → Variables). Desde ese momento cada
despliegue publica la API antes que la web.

### Cada despliegue

1. GitHub publica la API y el worker, y los sube a una carpeta de versión nueva.
2. `comgas-api-release activate` aplica las **migraciones** y los datos de arranque.
   Si fallan, no se activa nada y el despliegue se para.
3. Cambia la versión activa, reinicia los dos servicios y espera a que `/health`
   responda `Healthy` (60 s). **Si no responde, vuelve sola a la versión anterior** y el
   despliegue se para sin tocar la web.
4. Sube la web, y al final comprueba la web y `/api/health` por HTTPS.

Con `DEPLOY_API=true`, la web que se publica también se compila en modo `api`: todo sale
de la API y de su base de datos.
Los tests de la web se pasan siempre con los datos de ejemplo. Para volver a la web con
datos de ejemplo, pon la variable a `false` y despliega (la API sigue en marcha con la
versión que tenga, pero dejan de publicarse versiones nuevas).

Las migraciones no se deshacen al volver atrás. Por eso cada migración tiene que
funcionar también con la versión anterior de la API: añadir tablas o columnas, sí;
borrar o renombrar, en dos despliegues (primero se deja de usar, después se borra).

### Volver atrás

La acción `volver-atras` de GitHub vuelve atrás la web y, con `DEPLOY_API=true`, la API.
Desde el VPS:

```bash
sudo comgas-api-release list test
sudo comgas-api-release rollback test
sudo comgas-api-release activate test 20261220120000-abc1234
```

### Primer administrador del panel

El panel (`/admin`) solo admite gestores invitados, y la invitación normal llega por
correo. Para el primer administrador, mientras el correo no esté contratado (F2-32), el
servidor escribe el enlace en pantalla. Como root, con la API ya desplegada en ese entorno:

```bash
sudo comgas-api-release create-admin test <correo> "Nombre Apellido"
```

- `<correo>` es con lo que entrará: usa uno que esa persona lea, porque cuando haya correo
  le llegarán ahí los enlaces para restablecer la contraseña.
- Muestra el enlace para crear la contraseña; **vale 48 horas**. Ábrelo tú o házselo
  llegar a esa persona por un canal privado: quien lo tenga puede crear la contraseña.
- Después, en `/login`, entra con el correo y la contraseña y activa el **doble factor**
  con una app de autenticación (Google Authenticator, Microsoft Authenticator…).
- Si el enlace caduca antes de usarlo, repite la orden con el mismo correo: da uno nuevo.
- Solo sirve para el **primero**. Si ya hay un administrador, se niega. No envía ningún
  correo, y `deploy` no la puede ejecutar.
- Cada entorno tiene sus usuarios: para producción, lo mismo con `production`.

### Gestores

Igual que el primer administrador, mientras no haya correo el servidor escribe en pantalla
el enlace para crear la contraseña. Puede haber varios gestores:

```bash
sudo comgas-api-release create-manager test <correo> "Nombre"
```

- El enlace **vale 48 horas**; si caduca antes de usarlo, repite la orden con el mismo correo.
- Un gestor entra **solo con la contraseña**. Mientras se prueba la web, el administrador
  tampoco necesita el doble factor (ver «Doble factor» más abajo).
- Se niega si ese correo ya es de un administrador, de un gestor dado de baja o de alguien
  que ya tiene contraseña. `deploy` no la puede ejecutar.
- **Un gestor necesita al menos un punto de entrega:** solo ve los pedidos y los clientes de los suyos, y esta orden
  no se los asigna. Hasta que un administrador se los marque en «Equipo», no ve ninguno. Puede llevar varios puntos,
  y un punto puede tener varios gestores. Los ve en «Mis puntos de entrega», sin poder cambiarlos, y filtra por ellos
  sus pedidos.

### Cupos de venta

**Sin cupo no se vende.** Cada producto sale como agotado en cada punto hasta que la gerencia comercial o un
administrador dice en «Cupos de venta» cuántas unidades quedan. También ocurre con un producto o un punto nuevos.
Cada pedido descuenta las suyas al hacerse y las devuelve si se cancela o nadie lo paga en 24 horas. En la compra se elige primero el punto y solo se ofrece lo que queda en él. En desarrollo se cargan 1000 de cada uno.

Con 0 unidades se puede poner la fecha en que vuelve la venta. El cliente la ve con una disculpa en la compra y en
«Puntos de entrega» hasta ese día. **La venta no se abre sola:** hay que volver a poner unidades.

En «Estadísticas de ventas» se ve la evolución entre dos fechas, con la hora de Cuba: por días hasta un mes, por semanas
hasta medio año y por meses a partir de ahí. Solo cuenta lo pagado y sin cancelar. Se compara con los mismos días justo
antes y, si la última fecha es hoy, hasta el mismo momento, porque el día está a medias.

La gerencia comercial consulta además los pedidos, los clientes de cada punto y sus contratos, sin poder
cambiarlos. Un cliente sale en todos los puntos donde tiene algún pedido.

### Consultas, quejas y sugerencias

Las consultas llegan desde «Contacto» y las demás, desde «Quejas y sugerencias». Las envía cualquiera desde la web, también sin cuenta (10 por hora desde la misma IP). Quien la envía recibe un correo
con su número, y el equipo otro con todo lo que cuenta, en el buzón de `Complaints__NotificationAddress` (por defecto,
`info@energycomgas.com`; vacío, no se avisa). Se ven en «Mensajes», para la gerencia comercial y los
administradores. **La respuesta se escribe por correo**, y después se marca allí como respondido.
Las consultas no cuentan en el resumen por punto de entrega.

### Clientes: confirmar el correo a mano

Un cliente se da de alta en la web (`/signup`) y entra con su contraseña al momento, con el correo sin
confirmar. La API le envía un enlace para confirmarlo, que vale 24 horas, pero mientras no haya correo del
dominio (F2-32) no le llega. Si se comprueba por otra vía que el correo es suyo, se confirma a mano:

```bash
sudo comgas-api-release confirm-email test <correo del cliente>
```

Solo sirve para clientes activos y no envía nada. Como los demás comandos de usuarios, el usuario `deploy`
no puede ejecutarlo.

### Doble factor

Mientras se prueba la web, **nadie está obligado** a usar el doble factor: ni clientes, ni gestores, ni el
administrador. Para volver a exigírselo a los administradores, añade a `/etc/comgas/api-<entorno>.env`:

```bash
Accounts__AdministratorsRequireTwoFactor=true
```

y reinicia la API con `sudo systemctl restart comgas-api@<entorno>`. Quien ya lo tenga activado sigue dando
el código al entrar. Para quitárselo a una cuenta (por ejemplo, al administrador que lo activó cuando era
obligatorio, o a quien ha perdido el móvil):

```bash
sudo comgas-api-release disable-two-factor test <correo>
```

La cuenta vuelve a entrar solo con su contraseña. `deploy` no puede ejecutarlo.

### Cambiar el correo de una cuenta

```bash
sudo comgas-api-release change-email test <correo> <correo nuevo>
```

La cuenta conserva su contraseña y su historial, y entra con el correo nuevo. Los enlaces de contraseña enviados
antes dejan de valer. Usa solo un buzón que controles: ahí llegan los enlaces para recuperar la contraseña. `deploy`
no puede ejecutarlo.

El correo nuevo de un cliente queda sin confirmar y no puede comprar hasta que se confirme con `confirm-email`.

### Pedidos de ejemplo (solo pruebas)

Para probar el panel del gestor con pedidos en todos los estados, sin hacer cada compra:

```bash
sudo comgas-api-release create-sample-orders test                      # 16 pedidos, en todos los estados
sudo comgas-api-release create-sample-orders test <correo del cliente>  # y dos más de ese cliente
sudo comgas-api-release delete-sample-orders test                      # los borra
```

- Con el correo, el cliente tiene que haber comprado al menos una vez (así tiene su contrato); sus dos pedidos salen en «Mis pedidos».
- Repetir `create-sample-orders` los sustituye, con fechas nuevas. Borrarlos no toca ningún otro pedido ni contrato.
- En producción se niega. `deploy` no puede ejecutarlo.

### Pagos simulados (solo pruebas)

En pruebas, «Pagar» lleva a una página que aprueba o rechaza el pago sin cobrar nada, para recorrer la compra entera. Lo activa `provision-api.sh`, que añade esta línea a `/etc/comgas/api-test.env` (se puede repetir en un servidor ya preparado):

```
PaymentGateway__Provider=Fake
```

- Para quitarlos, deja el valor vacío (`PaymentGateway__Provider=`) y ejecuta `sudo systemctl restart comgas-api@test`. Si borras la línea, `provision-api.sh` la vuelve a poner.
- Al aprobar un pago, el pedido recibe su código QR de recogida. Va cifrado en la base de datos con las claves de `/var/lib/comgas/<entorno>/keys`: si se pierden, los QR de los pedidos sin entregar dejan de poder leerse.
- Un pedido se puede entregar en cuanto está en «Listo para recoger», aunque no hayan pasado 72 horas del pago, que es lo más que se promete. El cliente no puede cancelar una compra pagada. El equipo sí puede cancelar un pedido sin entregar desde su ficha, por ejemplo si no se puede servir; el dinero lo devuelve después un administrador.
- Un pedido que nadie paga en 24 horas se cancela solo (lo revisa `comgas-worker` cada 10 minutos) y se avisa por correo a quien lo hizo.
- En producción no hay pasarela y «Pagar» sale desactivado. La API ignora `PaymentGateway__Provider=Fake` con la base de datos `comgas_production`.

#### Ensayar la compra en producción con una sola cuenta

Una cuenta de cliente puede usar el pago simulado en producción. El resto sigue viendo «Pagar» desactivado. Añade su correo a `/etc/comgas/api-production.env` y reinicia la API:

```
PaymentGateway__TestAccountEmail=<correo de la cuenta>
```

- La cuenta tiene que tener el correo confirmado y la sesión abierta. Quien entre en ella puede conseguir un QR sin pagar: usa una contraseña larga y única.
- Solo se pagan así los pedidos hechos con la cuenta ya configurada. **El equipo los ve igual que los demás**, sin nada que diga que no se han cobrado: avisa en los puntos para que no entreguen producto por ellos. Cuentan como cualquier otro: descuentan cupo y suman en «Inicio», en las ventas y en las estadísticas.
- **Al terminar**, borra la línea, reinicia la API y borra los pedidos. También borra sus pagos y los cilindros que se registraron al entregarlos, y dejan de sumar en las cifras. El cupo que descontaron no vuelve: revísalo en «Cupos de venta».

```bash
sudo comgas-api-release delete-test-orders production
```

Hay que hacerlo antes de conectar la pasarela real. Los correos que ya se enviaron no se pueden deshacer.

### Copias de seguridad

Cada día a las 07:30 UTC, `comgas-db-backup` copia las dos bases de datos en
`/var/backups/comgas/` (solo root) y **comprueba cada copia restaurándola** en una base de
datos aparte. Guarda las 14 últimas. Para ver la última y lanzarla a mano:

```bash
systemctl list-timers comgas-db-backup.timer
sudo journalctl -u comgas-db-backup -n 20
sudo systemctl start comgas-db-backup
```

**Limitación**: las copias están en el mismo disco que la base de datos. Protegen de un
error (un borrado, una migración mala), pero no de perder el VPS. Antes de guardar
contratos reales hay que sacarlas del servidor (copias NFS de Dinahosting u otro
almacenamiento). Está aplazado a petición del cliente.

Para restaurar una copia (por ejemplo en pruebas), con los servicios parados:

```bash
sudo systemctl stop comgas-api@test comgas-worker@test
gunzip -c /var/backups/comgas/test-<fecha>.sql.gz | sudo mysql
sudo systemctl start comgas-api@test comgas-worker@test
```

La copia lleva `CREATE DATABASE` y `USE`, así que vuelve a la misma base de datos.

### Avisos de caídas y copias

`comgas-health-check` revisa producción cada 5 minutos y escribe un correo cuando aparece un
problema, cada 24 horas si sigue y cuando se resuelve. Se instala una vez, como root, y no
reinicia nada de la web. Manda un correo de prueba:

```bash
cd /root/comgas-platform && git pull
deploy/server/setup-alerts.sh --to <correo>
```

- Varios destinatarios, separados por comas. Mejor un correo que **no** sea del dominio: si
  falla el del dominio, el aviso no llegaría. Los avisos no llevan datos de clientes.
- Para cambiar el correo, se repite con otro `--to`.

**Servicio externo.** Si se apaga el VPS o falla el correo, no puede avisar él mismo. Hace
falta un servicio de fuera (Better Stack, Healthchecks.io, UptimeRobot...) que:

1. Reciba una llamada en cada revisión y avise si deja de recibirla (un «heartbeat», cada 5
   minutos y con 15 de margen). Su dirección va en `--heartbeat-url`. Es secreta: quien la
   tenga puede hacer creer que todo va bien.
2. Visite desde fuera `https://www.<dominio>/` y `https://www.<dominio>/api/health` (esta
   debe contener `Healthy`) y avise si no responden.

```bash
deploy/server/setup-alerts.sh --heartbeat-url <dirección>
```

Para ver la última revisión, o mandar otro correo de prueba:

```bash
journalctl -u comgas-health-check -n 5
comgas-health-check --test
```

| Aviso                                  | Qué mirar                                                                           |
| -------------------------------------- | ----------------------------------------------------------------------------------- |
| La API no responde                     | `systemctl status comgas-api@production mysql` y su `journalctl -u`.                |
| El worker está parado                  | `systemctl restart comgas-worker@production` y `journalctl -u`.                     |
| La web no responde                     | `nginx -t`, `systemctl status nginx` y el DNS: `dig +short www.<dominio>`.          |
| No responde a través de la web         | `nginx -t` y `tail -50 /var/log/nginx/error.log`.                                   |
| La copia ha fallado o es antigua       | `journalctl -u comgas-db-backup -n 20`; a mano: `systemctl start comgas-db-backup`. |
| Correos sin enviar o esperando         | La consulta de abajo. Si es la contraseña del buzón, `Smtp__Password` en el `.env`. |
| El certificado caduca                  | `certbot renew` y su mensaje de error.                                              |
| El disco está lleno                    | `df -h` y `du -xh / --max-depth=2 \| sort -h \| tail`.                              |
| El servicio externo no recibe llamadas | El VPS está apagado, o `journalctl -u comgas-health-check -n 20`.                   |

```bash
mysql -t -e "SELECT Template_Code, ID_Outbox_Email_Status AS Estado, Attempts_Quantity AS Intentos, LEFT(Last_Error,150) AS Error, Created_At FROM comgas_production.OutboxEmails WHERE ID_Outbox_Email_Status <> 2 ORDER BY Created_At DESC LIMIT 10"
```

Antes de un trabajo largo en el servidor: `systemctl stop comgas-health-check.timer`, y
después `systemctl start comgas-health-check.service comgas-health-check.timer`.

## Problemas frecuentes

| Síntoma                            | Qué mirar                                                                   |
| ---------------------------------- | --------------------------------------------------------------------------- |
| El despliegue falla en «Clave SSH» | Faltan `DEPLOY_SSH_KEY` o `DEPLOY_KNOWN_HOSTS`.                             |
| Falla en «Conectar con el VPS»     | Corte de red: se relanza solo (ver «Si no conecta»). `journalctl -u ssh`.   |
| `Host key verification failed`     | El VPS se reinstaló o la huella no es la suya: repite el paso de la huella. |
| `Permission denied (publickey)`    | La clave pública no está en `/home/deploy/.ssh/authorized_keys`.            |
| La web da 502/500                  | `sudo nginx -t` y `sudo tail -50 /var/log/nginx/error.log`.                 |
| El certificado no se emite         | DNS: `dig +short test.<dominio>`. Puerto 80 abierto: `sudo ufw status`.     |
| Una IP está bloqueada              | `sudo fail2ban-client status sshd`, y `sudo fail2ban-client unban <IP>`.    |
| La API da 502 en `/api/`           | `systemctl status comgas-api@test` y `journalctl -u comgas-api@test -n 50`. |
| «la API no responde en /health»    | La versión nueva no arranca; ya se volvió a la anterior. Mira el journal.   |
| «las migraciones han fallado»      | No se activó nada. Mira la salida del despliegue y `/var/log/mysql/`.       |
| Falla «Copia de la base de datos»  | `systemctl status comgas-db-backup` y `journalctl -u comgas-db-backup`.     |

## Pruebas sin VPS

El flujo «Despliegue (CI)» las ejecuta en cada pull request que toca `deploy/`, la web
o los flujos de despliegue. En local, con Linux, Docker y Nginx:

```bash
deploy/test/test-release.sh                              # versiones y vuelta atrás
deploy/test/test-health-check.sh                         # avisos de caídas, copias, correo, disco...
deploy/test/test-upload-retry.sh                         # reintentos de la subida si se corta la red
deploy/test/test-retry-deploy.sh                         # cuándo se relanza un despliegue que no conecta
deploy/test/test-nginx.sh Comgas.Front/dist              # Nginx real: cabeceras, caché, contraseña, HTTPS
deploy/test/test-provision.sh Comgas.Front/dist          # VPS simulado: Ubuntu 24.04 limpio en Docker,
                                                         # provisión, subida por SSH y vuelta atrás
```

La API en un VPS simulado (Ubuntu 24.04 con systemd en Docker, MySQL 8.4 del repositorio
oficial, dos versiones, una versión rota que vuelve sola a la anterior, vuelta atrás por
SSH y copia de la base de datos). Primero se publica como en el despliegue:

```bash
cd Comgas.Api
dotnet publish src/microservices/comgas.host -c Release -r linux-x64 --self-contained -o ../publish/api
dotnet publish src/microservices/comgas.worker -c Release -r linux-x64 --self-contained -o ../publish/worker
cd .. && deploy/test/test-provision-api.sh publish
```

Si apt tiene que pasar por un proxy con su propia CA: `COMGAS_TEST_CA=<fichero .crt>`.

Para ejecutar las pruebas de extremo a extremo detrás de Nginx, con HTTPS, contraseña y
la CSP estricta:

```bash
KEEP_RUNNING=1 deploy/test/test-nginx.sh Comgas.Front/dist
source "$(cat deploy/test/.nginx-prefix)/credentials"
cd Comgas.Front
E2E_BASE_URL=https://test.comgas-demo.test:18443 E2E_USER=demo E2E_PASSWORD="$E2E_PASSWORD" \
  E2E_HOST_RULES="MAP *.comgas-demo.test 127.0.0.1" yarn e2e
```
