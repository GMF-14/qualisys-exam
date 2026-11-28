using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PortalProveedores.Infrastructure.Persistence.Converters;

/// <summary>
/// La columna <c>datetime2</c> de SQL Server no guarda la zona horaria: al leerla, EF Core
/// devuelve <see cref="DateTimeKind.Unspecified"/> y la API la serializaría sin la "Z" de UTC.
/// Todas las fechas del modelo se guardan en UTC, así que al leer se marcan explícitamente como tales.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
