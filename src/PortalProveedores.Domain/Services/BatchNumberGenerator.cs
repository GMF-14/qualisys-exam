namespace PortalProveedores.Domain.Services;

/// <summary>
/// Genera el número de lote (BatchNumber) interno de una entrada de mercancía.
/// </summary>
/// <remarks>
/// Regla de negocio del enunciado (sección 2.3):
/// <c>[WhsCode]-[yyyyMMdd]-[Últimos 4 caracteres del TAG]</c>; si el TAG viene vacío
/// o tiene menos de 4 caracteres, esa sección es <c>"0000"</c>.
/// <para>
/// Es una función pura (no consulta el reloj ni la base de datos): la fecha la decide
/// quien la invoca. Así la regla se prueba de forma determinista y no depende de la
/// zona horaria del servidor.
/// </para>
/// </remarks>
public static class BatchNumberGenerator
{
    /// <summary>Cantidad de caracteres del TAG que se toman para el lote.</summary>
    public const int TagSuffixLength = 4;

    /// <summary>Valor usado cuando el TAG no aporta suficientes caracteres.</summary>
    public const string DefaultTagSuffix = "0000";

    private const string DateFormat = "yyyyMMdd";

    /// <param name="whsCode">Código del almacén donde se registra la entrada.</param>
    /// <param name="businessDate">Fecha de registro, ya expresada en la zona horaria del negocio.</param>
    /// <param name="tag">TAG opcional capturado por el usuario.</param>
    public static string Generate(string whsCode, DateOnly businessDate, string? tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(whsCode);

        var date = businessDate.ToString(DateFormat, System.Globalization.CultureInfo.InvariantCulture);
        return $"{whsCode}-{date}-{GetTagSuffix(tag)}";
    }

    /// <summary>
    /// Obtiene la sección del TAG. Un TAG de exactamente 4 caracteres se usa completo;
    /// solo uno vacío, con puros espacios o más corto se sustituye por "0000".
    /// </summary>
    private static string GetTagSuffix(string? tag)
    {
        // Se recortan los espacios extremos: "  AB12  " equivale a "AB12" (interpretación A-02).
        var normalizedTag = tag?.Trim();

        if (string.IsNullOrEmpty(normalizedTag) || normalizedTag.Length < TagSuffixLength)
        {
            return DefaultTagSuffix;
        }

        return normalizedTag[^TagSuffixLength..];
    }
}
