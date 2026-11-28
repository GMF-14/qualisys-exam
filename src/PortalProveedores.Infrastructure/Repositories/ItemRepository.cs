using Microsoft.EntityFrameworkCore;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Domain.Entities;
using PortalProveedores.Infrastructure.Persistence;

namespace PortalProveedores.Infrastructure.Repositories;

public sealed class ItemRepository(PortalProveedoresDbContext context) : IItemRepository
{
    public async Task<IReadOnlyList<Item>> ListAsync(CancellationToken cancellationToken) =>
        await context.Items
            .AsNoTracking()
            .OrderBy(item => item.ItemCode)
            .ToListAsync(cancellationToken);

    // Con seguimiento: el servicio modifica o da de baja el artículo obtenido.
    public Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        context.Items.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    // Con seguimiento: el artículo se asocia a la nueva entrada de mercancía que se guardará.
    public Task<Item?> GetByCodeAsync(string itemCode, CancellationToken cancellationToken) =>
        context.Items.FirstOrDefaultAsync(item => item.ItemCode == itemCode, cancellationToken);

    public Task<bool> CodeExistsAsync(string itemCode, CancellationToken cancellationToken) =>
        context.Items
            .IgnoreQueryFilters()
            .AnyAsync(item => item.ItemCode == itemCode, cancellationToken);

    public void Add(Item item) => context.Items.Add(item);
}
