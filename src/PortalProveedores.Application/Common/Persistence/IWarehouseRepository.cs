using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Common.Persistence;

/// <summary>Acceso de solo lectura al catálogo de almacenes.</summary>
public interface IWarehouseRepository
{
    Task<IReadOnlyList<Warehouse>> ListAsync(CancellationToken cancellationToken);

    Task<Warehouse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<Warehouse?> GetByCodeAsync(string whsCode, CancellationToken cancellationToken);
}
