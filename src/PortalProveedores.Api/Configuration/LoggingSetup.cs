using Serilog;
using Serilog.Events;
using Serilog.Filters;

namespace PortalProveedores.Api.Configuration;

/// <summary>
/// Configura Serilog: consola para el diagnóstico en desarrollo y Docker, y un archivo
/// de texto que guarda únicamente advertencias y errores (requisito 2.4).
/// </summary>
internal static class LoggingSetup
{
    // Cada línea incluye la fecha, el nivel y el mensaje; el mensaje lleva el tipo de error
    // (ver GlobalExceptionHandler) y, en errores inesperados, la traza de la excepción.
    private const string FileOutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}";

    public static void AddErrorFileLogging(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection(ErrorLoggingOptions.SectionName).Get<ErrorLoggingOptions>()
            ?? new ErrorLoggingOptions();

        var filePath = Path.IsPathRooted(options.FilePath)
            ? options.FilePath
            : Path.Combine(builder.Environment.ContentRootPath, options.FilePath);

        builder.Services.AddSerilog((services, configuration) => configuration
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.Logger(errorFile => errorFile
                // EF Core registra por su cuenta los fallos de base de datos (con la traza completa)
                // antes de lanzar la excepción, que después registra GlobalExceptionHandler. Se
                // excluyen del archivo para que cada error aparezca una sola vez y con el formato
                // fecha/tipo/mensaje; en la consola se conservan para el diagnóstico.
                .Filter.ByExcluding(Matching.FromSource("Microsoft.EntityFrameworkCore"))
                .WriteTo.File(
                    filePath,
                    restrictedToMinimumLevel: LogEventLevel.Warning,
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: FileOutputTemplate,
                    // Permite que varias instancias (o un visor) lean el archivo mientras se escribe.
                    shared: true)));
    }
}
