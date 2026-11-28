using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PortalProveedores.Application.Common.Exceptions;

namespace PortalProveedores.Api.ErrorHandling;

/// <summary>
/// Punto único de manejo de excepciones (sección 2.4 del enunciado): traduce cada excepción
/// a una respuesta estandarizada <see cref="ProblemDetails"/> (RFC 9457) y la registra en la bitácora.
/// </summary>
/// <remarks>
/// Centralizarlo aquí evita bloques try/catch repetidos en los controladores y garantiza
/// que todas las respuestas de error tengan el mismo formato.
/// </remarks>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorMessage =
        "Ocurrió un error inesperado al procesar la solicitud. Si el problema persiste, " +
        "comuníquese con el administrador e indique el traceId de esta respuesta.";

    /// <summary>Código no estándar (popularizado por nginx) para solicitudes abandonadas por el cliente.</summary>
    private const int ClientClosedRequestStatusCode = 499;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Si el cliente cerró la conexión, la cancelación no es un error de la aplicación:
        // no hay a quién responder y no debe ensuciar la bitácora de errores.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Solicitud cancelada por el cliente: {Request}",
                $"{httpContext.Request.Method} {httpContext.Request.Path}");
            httpContext.Response.StatusCode = ClientClosedRequestStatusCode;
            return true;
        }

        var problem = CreateProblemDetails(exception);
        LogError(httpContext, exception, problem.Status!.Value);

        httpContext.Response.StatusCode = problem.Status.Value;
        var written = await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });

        // El servicio no escribe nada si el cliente no acepta JSON (p. ej. Accept: text/plain).
        // Devolver false haría que el middleware registrara la excepción otra vez como no
        // controlada y respondiera sin detalle; se escribe el ProblemDetails de todos modos.
        if (!written)
        {
            await httpContext.Response.WriteAsJsonAsync(
                problem,
                problem.GetType(),
                options: null,
                contentType: "application/problem+json",
                cancellationToken: cancellationToken);
        }

        return true;
    }

    private static ProblemDetails CreateProblemDetails(Exception exception) => exception switch
    {
        ValidationException validation => new ValidationProblemDetails(
            validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "La solicitud contiene datos inválidos.",
        },
        BusinessRuleException => Problem(StatusCodes.Status400BadRequest, "Regla de negocio incumplida.", exception.Message),
        NotFoundException => Problem(StatusCodes.Status404NotFound, "Recurso no encontrado.", exception.Message),
        ConflictException => Problem(StatusCodes.Status409Conflict, "Conflicto con el estado actual del recurso.", exception.Message),

        // Errores que Kestrel detecta en la propia solicitud (p. ej. cuerpo demasiado grande → 413).
        // Son errores del cliente: conservan su código en lugar de convertirse en un 500.
        BadHttpRequestException badRequest => Problem(badRequest.StatusCode, "La solicitud no es válida.", badRequest.Message),

        // El detalle técnico de un error inesperado se escribe solo en la bitácora:
        // exponerlo al cliente podría revelar información interna (rutas, consultas SQL, etc.).
        _ => Problem(StatusCodes.Status500InternalServerError, "Error interno del servidor.", UnexpectedErrorMessage),
    };

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    /// <summary>
    /// Registra fecha (la agrega la plantilla de la bitácora), tipo y mensaje del error.
    /// Los errores del cliente (4xx) se registran como advertencia y los del servidor (5xx)
    /// como error con la traza completa, para distinguirlos al revisar el archivo.
    /// </summary>
    private void LogError(HttpContext httpContext, Exception exception, int statusCode)
    {
        var errorType = exception.GetType().Name;
        var errorMessage = GetLogMessage(exception);
        var request = $"{httpContext.Request.Method} {httpContext.Request.Path}";

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception,
                "Tipo: {ErrorType} | Mensaje: {ErrorMessage} | Solicitud: {Request} | Estado: {StatusCode}",
                errorType, errorMessage, request, statusCode);
        }
        else
        {
            logger.LogWarning(
                "Tipo: {ErrorType} | Mensaje: {ErrorMessage} | Solicitud: {Request} | Estado: {StatusCode}",
                errorType, errorMessage, request, statusCode);
        }
    }

    /// <summary>
    /// El mensaje por defecto de FluentValidation ocupa varias líneas; se resume en una sola
    /// para que cada error sea una línea legible (y fácil de buscar) en la bitácora.
    /// </summary>
    private static string GetLogMessage(Exception exception) => exception is ValidationException validation
        ? string.Join("; ", validation.Errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}"))
        : exception.Message;
}
