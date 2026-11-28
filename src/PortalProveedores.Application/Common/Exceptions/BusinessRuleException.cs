namespace PortalProveedores.Application.Common.Exceptions;

/// <summary>
/// La solicitud es sintácticamente válida pero incumple una regla de negocio
/// (p. ej. registrar una entrada de un artículo dado de baja). La API la traduce a HTTP 400.
/// </summary>
public sealed class BusinessRuleException(string message) : Exception(message);
