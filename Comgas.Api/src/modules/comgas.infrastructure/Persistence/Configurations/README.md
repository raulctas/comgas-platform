# Configuraciones de EF Core

Una clase `IEntityTypeConfiguration<T>` por agregado, en la carpeta de su agregado (por ejemplo, `Orders/OrderConfiguration.cs`). `ComgasDbContext` las registra todas con `ApplyConfigurationsFromAssembly`.

Las convenciones del modelo de datos se aplican solas después de estas configuraciones (`ComgasDbContextBase`):

- Tablas en plural (`OrderLines`) y columnas en Pascal_Snake (`Holder_Phone`).
- `ID_<Entidad>` para la clave primaria y la foránea.
- Restricciones `PK_`, `FK_`, `UK_` e `IDX_`, sin borrado en cascada.
- Filtro de borrado lógico y `Row_Version` como token de concurrencia.

Aquí solo hay que poner lo que no sale de las convenciones:

- Longitudes de texto (por defecto, `VARCHAR(255)`).
- Importes, pesos, divisas y países: `IsAmount()`, `IsWeight()`, `IsCurrency()` e `IsCountry()`.
- Índices únicos de negocio: `HasActiveUniqueIndex()`.
- Nombres que no siguen la regla general, por ejemplo `Electronic_NCF`.

Las migraciones están en `Persistence/Migrations`. Se generan con:

```bash
dotnet tool restore
dotnet ef migrations add <VerboYQueCambia> --project src/modules/comgas.infrastructure --output-dir Persistence/Migrations
```
