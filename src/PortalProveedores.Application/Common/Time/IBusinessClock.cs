namespace PortalProveedores.Application.Common.Time;

/// <summary>
/// Reloj de la aplicación. Separa el instante técnico (UTC, para auditoría)
/// de la fecha de negocio (zona horaria local, para el número de lote).
/// </summary>
public interface IBusinessClock
{
    DateTime UtcNow { get; }

    /// <summary>Fecha actual en la zona horaria configurada en <see cref="BusinessTimeOptions"/>.</summary>
    DateOnly BusinessToday { get; }
}
