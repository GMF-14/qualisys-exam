using Microsoft.Extensions.Options;

namespace PortalProveedores.Application.Common.Time;

/// <summary>
/// Implementación basada en <see cref="TimeProvider"/>, que en pruebas se sustituye por un
/// reloj falso para fijar la fecha y verificar el lote de forma determinista.
/// </summary>
public sealed class BusinessClock(TimeProvider timeProvider, IOptions<BusinessTimeOptions> options) : IBusinessClock
{
    // Se resuelve una sola vez: si el identificador no existe, la aplicación falla al
    // arrancar (ver ValidateOnStart en DependencyInjection) y no al registrar la primera entrada.
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly BusinessToday =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _timeZone));
}
