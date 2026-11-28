using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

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

        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}
