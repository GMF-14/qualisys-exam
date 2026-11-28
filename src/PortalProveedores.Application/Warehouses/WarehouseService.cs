using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Common.Persistence;

namespace PortalProveedores.Application.Warehouses;

public sealed class WarehouseService(IWarehouseRepository warehouses) : IWarehouseService
{
    public async Task<IReadOnlyList<WarehouseResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var result = await warehouses.ListAsync(cancellationToken);
        return result.Select(warehouse => warehouse.ToResponse()).ToList();
    }

    public async Task<WarehouseResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var warehouse = await warehouses.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("el almacén", id);

        return warehouse.ToResponse();
    }
}
