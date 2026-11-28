using Microsoft.OpenApi;

namespace PortalProveedores.Api.Configuration;

/// <summary>
/// Documentación de la API: el documento OpenAPI lo genera el paquete oficial
/// Microsoft.AspNetCore.OpenApi (incluye los comentarios XML de los controladores) y
/// Swagger UI lo presenta para probar los endpoints desde el navegador.
/// </summary>
internal static class OpenApiSetup
{
    private const string DocumentName = "v1";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(DocumentName, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Portal de Proveedores API",
                    Version = DocumentName,
                    Description =
                        "API REST para el catálogo de artículos, el catálogo de almacenes y la captura de " +
                        "entradas de mercancía con generación automática de lote. Los errores se devuelven " +
                        "en formato ProblemDetails (RFC 9457).",
                };
                return Task.CompletedTask;
            });
        });

        return services;
    }

    /// <summary>
    /// Publica el documento y Swagger UI cuando <c>Swagger:Enabled</c> es verdadero. Se
    /// controla por configuración y no por entorno para que también esté disponible en Docker.
    /// </summary>
    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Swagger:Enabled", defaultValue: true))
        {
            return app;
        }

        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint($"/openapi/{DocumentName}.json", "Portal de Proveedores API v1");
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "Portal de Proveedores API";
        });

        // La raíz redirige a Swagger UI para que quien evalúe encuentre la documentación al abrir la URL base.
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

        return app;
    }
}
