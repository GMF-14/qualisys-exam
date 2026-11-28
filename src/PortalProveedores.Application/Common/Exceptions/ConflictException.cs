namespace PortalProveedores.Application.Common.Exceptions;

/// <summary>
/// La operación viola una restricción de unicidad (p. ej. un ItemCode repetido). La API la traduce a HTTP 409.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
