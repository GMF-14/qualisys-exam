namespace PortalProveedores.Api.Configuration;

/// <summary>Configuración de la bitácora de errores (sección <c>ErrorLogging</c>).</summary>
public sealed class ErrorLoggingOptions
{
    public const string SectionName = "ErrorLogging";

    /// <summary>
    /// Ruta del archivo de texto. Si es relativa, se resuelve contra la carpeta raíz de la
    /// aplicación. Serilog inserta la fecha antes de la extensión y crea un archivo por día
    /// (p. ej. <c>logs/errores-20261128.log</c>).
    /// </summary>
    public string FilePath { get; set; } = "logs/errores-.log";
}
