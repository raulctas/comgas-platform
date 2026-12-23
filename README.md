# Comgas

Plataforma web de venta de GLP en Cuba. Vende y factura ENERGY & COMGAS SRL (República Dominicana); la entrega en Cuba la realiza COMGAS SURL en sus puntos de entrega.

| Carpeta | Contenido |
| --- | --- |
| `Comgas.Front` | Web en React, Vite y TypeScript: web pública, cuenta del cliente y panel de gestión |
| `Comgas.Api` | API en ASP.NET Core y worker |
| `docs` | Runbook del servidor y del despliegue (`runbook.md`) y contrato OpenAPI |
| `deploy` | Preparación del VPS, Nginx y scripts de despliegue, con sus pruebas |

La definición completa del proyecto está en el documento de definición; las tareas, en los issues, agrupados por fases en los [milestones](https://github.com/raulctas/comgas-platform/milestones): la fase 3 es lo indispensable para vender y la 4, las mejoras.

## Entorno local

Con Docker instalado, desde la raíz del repositorio:

```bash
docker compose up
```

Arranca todo junto. La primera vez tarda unos minutos, porque descarga las imágenes, los paquetes de NuGet y los de la web.

| Servicio | Dirección | Qué es |
| --- | --- | --- |
| Web | http://localhost:5173 | Vite con recarga en caliente |
| API | http://localhost:5080 (`/health` para ver si está sana) | `dotnet watch`: se recompila al guardar |
| Worker | (sin dirección) | procesos en segundo plano y envío de correos. Tras cambiar su código: `docker compose restart worker` |
| Correos | http://localhost:8025 | Mailpit: aquí llegan todos los correos que se envían en local; no sale ninguno a internet |
| MySQL | `localhost:3306`, base de datos `comgas`, usuario y contraseña `comgas` | MySQL 8.4 |

- Al arrancar en desarrollo, la API aplica las migraciones y carga los datos de desarrollo. El worker espera a que termine.
- La web usa por defecto los datos simulados de la fase 1. Para que use la API: `COMGAS_WEB_API_MODE=api docker compose up` (en PowerShell, `$env:COMGAS_WEB_API_MODE="api"; docker compose up`). La web llama a `/api` y Vite lo pasa a la API, así que no hace falta CORS.
- `docker compose down` para el entorno y conserva los datos. `docker compose down --volumes` borra también la base de datos, que se vuelve a crear en el siguiente arranque.
- Los contenedores compilan en volúmenes de Docker, no en las carpetas `bin` y `obj` del proyecto, así que no interfieren con Visual Studio.

### Trabajar desde el IDE

Para depurar la API, el worker o la web, arranca en Docker solo los servicios y lanza el resto desde el IDE o la terminal:

```bash
docker compose up mysql mailpit
dotnet run --project Comgas.Api/src/microservices/comgas.host     # API en http://localhost:5080
dotnet run --project Comgas.Api/src/microservices/comgas.worker   # worker
cd Comgas.Front && yarn install && yarn dev                        # web en http://localhost:5173
```

Los perfiles de `launchSettings.json` (API y worker) usan el entorno Development, con la cadena de conexión de `appsettings.Development.json`, que apunta al MySQL del compose. En Visual Studio o Rider puedes arrancar la API y el worker a la vez configurando varios proyectos de inicio.

## Cómo se trabaja

- Un issue por tarea y un pull request por issue, con `Closes #n`.
- Ramas `feature/<nº issue>-<descripción>` y `fix/<nº issue>-<descripción>`.
- `main` solo se cambia por pull request con la CI en verde; fusión con squash.

## Despliegue

La web se publica en un VPS con Nginx: cada cambio en `main` va al entorno de pruebas y cada etiqueta `vX.Y.Z` a producción, con aprobación manual. El despliegue está apagado hasta que exista el VPS (variable `DEPLOY_HOST`). Cómo preparar el servidor, publicar y volver atrás: [docs/runbook.md](docs/runbook.md).
