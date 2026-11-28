using Microsoft.EntityFrameworkCore;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Domain.Entities;
using PortalProveedores.Infrastructure.Persistence;

namespace PortalProveedores.Infrastructure.Repositories;

public sealed class StockEntryRepository(PortalProveedoresDbContext context) : IStockEntryRepository
{
    public Task<StockEntry?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        context.StockEntries
            .AsNoTracking()
            // Sin esto, el filtro de baja lógica de Item ocultaría las entradas de artículos
            // dados de baja después de registrarlas, y el historial dejaría de ser consultable.
            .IgnoreQueryFilters()
            .Include(entry => entry.Item)
            .Include(entry => entry.Warehouse)
            .FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public void Add(StockEntry stockEntry) => context.StockEntries.Add(stockEntry);
}
