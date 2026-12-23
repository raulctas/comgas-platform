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
                       (las migraciones están en comgas.infrastructure/Persistence/Migrations)
  tests/               test.comgas.* (dominio, aplicación, infraestructura, integración, host, worker, arquitectura y clases base)
  build/               scripts de la CI
```

## Requisitos

- SDK de .NET 10 (`global.json` fija la banda 10.0.100 y acepta las posteriores).
- Docker, para los tests de integración (MySQL 8.4 en Testcontainers).

## Compilar y probar

```bash
cd Comgas.Api
dotnet restore
dotnet format --verify-no-changes   # estilo y analizadores
dotnet build                        # sin avisos: los avisos son errores
VSTEST_TESTHOST_SHUTDOWN_TIMEOUT=30000 dotnet test --settings coverage.runsettings --results-directory TestResults
python3 build/check-coverage.py TestResults   # 100 % de líneas y ramas
```

La CI (`.github/workflows/api-ci.yml`) hace lo mismo en cada pull request que toca `Comgas.Api/`. La variable `VSTEST_TESTHOST_SHUTDOWN_TIMEOUT` da tiempo a guardar la cobertura; sin ella se pueden perder líneas ya probadas. Además, `.github/workflows/local-ci.yml` arranca el `docker compose` y comprueba que la API, el worker, la web y Mailpit responden.

## Base de datos

- MySQL 8.4 con EF Core 9 y Pomelo 9. Pomelo no tiene versión para EF Core 10, y EF Core 9 funciona en .NET 10.
- Las convenciones del modelo de datos se aplican solas (`ComgasDbContextBase`): tablas en plural, columnas Pascal_Snake, `ID_<Entidad>`, restricciones `PK_`, `FK_`, `UK_` e `IDX_`, sin cascada, borrado lógico y `Row_Version`. Qué hay que configurar a mano está en `src/modules/comgas.infrastructure/Persistence/Configurations/README.md`.
- Los Guid v7 se guardan en `BINARY(16)` en el orden de su texto, que conserva el orden de creación.
- Las migraciones están en `src/modules/comgas.infrastructure/Persistence/Migrations`:

```bash
dotnet tool restore
dotnet ef migrations add <VerboYQueCambia> --project src/modules/comgas.infrastructure --output-dir Persistence/Migrations
```

Un test de integración falla si el modelo cambia sin su migración, y otro aplica todas las migraciones desde cero, las revierte y las vuelve a aplicar.

- Cadena de conexión: `ConnectionStrings:Comgas`. Sin ella, la API y el worker no arrancan. En desarrollo está en `appsettings.Development.json` y apunta al MySQL del `docker-compose.yml` de la raíz (ver "Entorno local" en el README principal).
- En el entorno Development, la API aplica las migraciones y carga los datos de desarrollo al arrancar (sección `DevelopmentDatabase`). Cada parte del modelo añade sus datos con una clase `IDevelopmentData`, que se registra con `AddDevelopmentData<T>()` en `AddComgasDevelopmentDatabase`. Los datos salen de la pestaña Datos iniciales de la definición. Se cargan en cada arranque, así que cada clase solo añade lo que falta. En pruebas y producción las migraciones se aplican en el despliegue (F2-06).

## Convenciones

- Versiones de paquetes en `Directory.Packages.props` (gestión central de NuGet); los proyectos no llevan versión.
- `Directory.Build.props`: .NET 10, nulos comprobados, analizadores `latest-recommended` y avisos como errores.
- Las clases base de aplicación y host usan el framework compartido de ASP.NET Core (`FrameworkReference`) para el registro de logs y la inyección de dependencias. Los tests de arquitectura impiden usar `Microsoft.AspNetCore` en el dominio y en la aplicación.
- Cada caso de uso es un command o una query con su handler `sealed`. Los controllers solo envían commands y queries por `ICommandSender` e `IQuerySender`.
- Los tests son MSTest, heredan de `ComgasTesterBase` (AutoFixture con Moq) y se llaman `Test{Clase}` con métodos `{Método}{Resultado}[When{Condición}]`.
