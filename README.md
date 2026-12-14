# Comgas

Plataforma web de venta de GLP en Cuba. Vende y factura ENERGY & COMGAS SRL (República Dominicana); la entrega en Cuba la realiza COMGAS SURL en sus puntos de entrega.

| Carpeta | Contenido |
| --- | --- |
| `Comgas.Front` | Web en React, Vite y TypeScript (fase 1: web pública) |
| `Comgas.Api` | API en ASP.NET Core (fase 2; de momento, solo su README) |
| `docs` | Runbook del servidor y del despliegue (`runbook.md`) y contrato OpenAPI |
| `deploy` | Preparación del VPS, Nginx y scripts de despliegue, con sus pruebas |

La definición completa del proyecto está en el documento de definición; las tareas, en los issues del milestone "Fase 1".

## Cómo se trabaja

- Un issue por tarea y un pull request por issue, con `Closes #n`.
- Ramas `feature/<nº issue>-<descripción>` y `fix/<nº issue>-<descripción>`.
- `main` solo se cambia por pull request con la CI en verde; fusión con squash.

## Despliegue

La web se publica en un VPS con Nginx: cada cambio en `main` va al entorno de pruebas y cada etiqueta `vX.Y.Z` a producción, con aprobación manual. El despliegue está apagado hasta que exista el VPS (variable `DEPLOY_HOST`). Cómo preparar el servidor, publicar y volver atrás: [docs/runbook.md](docs/runbook.md).
