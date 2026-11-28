namespace PortalProveedores.Application.Common.Persistence;

/// <summary>
/// Confirma en una sola transacción los cambios acumulados por los repositorios.
/// </summary>
/// <remarks>
/// La implementación debe traducir las violaciones de índices únicos a
/// <see cref="Exceptions.ConflictException"/>, para cubrir el caso de dos solicitudes
/// simultáneas que pasan la validación previa con el mismo código.
/// </remarks>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
