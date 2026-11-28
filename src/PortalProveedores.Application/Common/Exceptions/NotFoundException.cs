namespace PortalProveedores.Application.Common.Exceptions;

/// <summary>
/// El recurso solicitado por su Id no existe (o fue dado de baja). La API la traduce a HTTP 404.
/// </summary>
public sealed class NotFoundException(string resourceName, object key)
    : Exception($"No se encontró {resourceName} con Id '{key}'.");
