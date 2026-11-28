using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;

namespace PortalProveedores.Api.ErrorHandling;

/// <summary>
/// Respuesta para solicitudes que ni siquiera pueden convertirse al modelo esperado
/// (JSON mal formado, tipos incorrectos). Estas no llegan al manejador de excepciones,
/// por lo que aquí se registran también en la bitácora para no perder ningún error.
/// </summary>
internal static class InvalidModelStateResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(InvalidModelStateResponse));

        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => $"{entry.Key}: {string.Join(" ", entry.Value!.Errors.Select(e => e.ErrorMessage))}");

        logger.LogWarning(
            "Tipo: {ErrorType} | Mensaje: {ErrorMessage} | Solicitud: {Request} | Estado: {StatusCode}",
            "InvalidModelState",
            string.Join("; ", errors),
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}",
            StatusCodes.Status400BadRequest);

        // La fábrica de ProblemDetails agrega "type" y "traceId" igual que en el resto de errores.
        var problem = context.HttpContext.RequestServices
            .GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(
                context.HttpContext,
                context.ModelState,
                StatusCodes.Status400BadRequest,
                title: "La solicitud no tiene un formato válido.");

        return new ProblemDetailsActionResult(problem);
    }

    /// <summary>
    /// Serializa el <see cref="ValidationProblemDetails"/> ya construido como <c>application/problem+json</c>.
    /// </summary>
    /// <remarks>
    /// No se usa un <see cref="ObjectResult"/> porque el atributo <c>[Produces("application/json")]</c>
    /// de los controladores reemplaza su tipo de contenido. Tampoco <see cref="IProblemDetailsService"/>,
    /// porque su escritor para controladores reconstruye el objeto y descarta el diccionario <c>errors</c>.
    /// </remarks>
    private sealed class ProblemDetailsActionResult(ValidationProblemDetails problem) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            var httpContext = context.HttpContext;
            var serializerOptions = httpContext.RequestServices
                .GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;

            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status400BadRequest;
            return httpContext.Response.WriteAsJsonAsync(
                problem,
                problem.GetType(),
                serializerOptions,
                contentType: "application/problem+json",
                cancellationToken: httpContext.RequestAborted);
        }
    }
}
