using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>Los instantes se guardan y se leen siempre en UTC (DIN-12): al leer, MySQL no sabe la zona y EF la deja sin especificar.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
