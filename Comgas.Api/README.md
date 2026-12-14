# Comgas.Api

API REST de Comgas en ASP.NET Core (.NET 10), con DDD, arquitectura hexagonal y CQRS según wio.standards, sin Wio.Framework. Base de datos MySQL 8.4 con EF Core.

Se construye en la **fase 2**. La estructura de la solución, los casos de uso y los contratos están en la definición (pestañas Diseño de la API y Contratos de la API) y en `docs/openapi.yaml`.

```
Comgas.Api/
  Comgas.Api.sln
  src/
    building-blocks/   clases base: domain, application, infrastructure, host y testing
    modules/           comgas.common, comgas.domain, comgas.application, comgas.infrastructure
    microservices/     comgas.host (API) y comgas.worker (procesos en segundo plano)
  tests/               test.comgas.* (dominio, aplicación, infraestructura, integración, host, worker, arquitectura y clases base)
  build/               scripts de la CI
```

## Requisitos

- SDK de .NET 10 (`global.json` fija la banda 10.0.100 y acepta las posteriores).
- Para los tests de integración (desde F2-02): Docker, para MySQL en Testcontainers.

## Compilar y probar

```bash
cd Comgas.Api
dotnet restore
dotnet format --verify-no-changes   # estilo y analizadores
dotnet build                        # sin avisos: los avisos son errores
dotnet test --settings coverage.runsettings --results-directory TestResults
python3 build/check-coverage.py TestResults   # 100 % de líneas y ramas
```

La CI (`.github/workflows/api-ci.yml`) hace lo mismo en cada pull request que toca `Comgas.Api/`.

## Convenciones

- Versiones de paquetes en `Directory.Packages.props` (gestión central de NuGet); los proyectos no llevan versión.
- `Directory.Build.props`: .NET 10, nulos comprobados, analizadores `latest-recommended` y avisos como errores.
- Las clases base de aplicación y host usan el framework compartido de ASP.NET Core (`FrameworkReference`) para el registro de logs y la inyección de dependencias. Los tests de arquitectura impiden usar `Microsoft.AspNetCore` en el dominio y en la aplicación.
- Cada caso de uso es un command o una query con su handler `sealed`. Los controllers solo envían commands y queries por `ICommandSender` e `IQuerySender`.
- Los tests son MSTest, heredan de `ComgasTesterBase` (AutoFixture con Moq) y se llaman `Test{Clase}` con métodos `{Método}{Resultado}[When{Condición}]`.
