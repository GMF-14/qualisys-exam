namespace PortalProveedores.Application.Items;

/// <summary>Casos de uso del catálogo de artículos.</summary>
public interface IItemService
{
    Task<IReadOnlyList<ItemResponse>> ListAsync(CancellationToken cancellationToken);

    Task<ItemResponse> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<ItemResponse> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken);

    Task<ItemResponse> UpdateAsync(int id, UpdateItemRequest request, CancellationToken cancellationToken);

    /// <summary>Baja lógica: el artículo deja de aparecer en el catálogo, pero se conserva.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
