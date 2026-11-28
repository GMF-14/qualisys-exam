namespace PortalProveedores.Application.Common.Time;

/// <summary>
/// Configuración de la zona horaria del negocio (sección <c>BusinessTime</c> de appsettings).
/// </summary>
public sealed class BusinessTimeOptions
{
    public const string SectionName = "BusinessTime";

    /// <summary>
    /// Identificador IANA de la zona horaria con la que se calcula la fecha del lote.
    /// Por defecto Hermosillo (UTC-7, sin horario de verano), sede de la operación (A-01).
    /// </summary>
    public string TimeZoneId { get; set; } = "America/Hermosillo";
}
