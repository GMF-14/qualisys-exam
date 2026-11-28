using Microsoft.EntityFrameworkCore;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Domain.Entities;
using PortalProveedores.Infrastructure.Persistence;

namespace PortalProveedores.Infrastructure.Repositories;

public sealed class WarehouseRepository(PortalProveedoresDbContext context) : IWarehouseRepository
{
    public async Task<IReadOnlyList<Warehouse>> ListAsync(CancellationToken cancellationToken) =>
        await context.Warehouses
            .AsNoTracking()
            .OrderBy(warehouse => warehouse.WhsCode)
            .ToListAsync(cancellationToken);

    public Task<Warehouse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        context.Warehouses
            .AsNoTracking()
            .FirstOrDefaultAsync(warehouse => warehouse.Id == id, cancellationToken);

    // Con seguimiento: el almacén se asocia a la nueva entrada. Si se obtuviera sin
    // seguimiento, EF Core intentaría insertarlo de nuevo al guardar la entrada.
    public Task<Warehouse?> GetByCodeAsync(string whsCode, CancellationToken cancellationToken) =>
        context.Warehouses.FirstOrDefaultAsync(warehouse => warehouse.WhsCode == whsCode, cancellationToken);
}
