# Comgas.Api

API REST de Comgas en ASP.NET Core (.NET 10), con DDD, arquitectura hexagonal y CQRS según wio.standards, sin Wio.Framework. Base de datos MySQL con EF Core.

Se construye en la **fase 2**. La estructura de la solución, los casos de uso y los contratos están en la definición (pestañas Diseño de la API y Contratos de la API) y en `docs/openapi.yaml`.

```
Comgas.Api/
  Comgas.Api.sln
  src/
    building-blocks/   clases base propias
    modules/           comgas.common, comgas.domain, comgas.application, comgas.infrastructure
    microservices/     comgas.host (API) y comgas.worker (procesos en segundo plano)
    migrations/
  tests/
```
