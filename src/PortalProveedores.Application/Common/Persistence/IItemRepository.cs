using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Common.Persistence;

/// <summary>
/// Acceso a datos de artículos. Salvo <see cref="CodeExistsAsync"/>, todas las consultas
/// devuelven únicamente artículos activos (no dados de baja).
/// </summary>
public interface IItemRepository
{
    Task<IReadOnlyList<Item>> ListAsync(CancellationToken cancellationToken);

    Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<Item?> GetByCodeAsync(string itemCode, CancellationToken cancellationToken);

    /// <summary>
    /// Indica si el código ya está en uso, incluyendo artículos dados de baja:
    /// un código no se reutiliza para no mezclar el historial de entradas (A-03).
    /// </summary>
    Task<bool> CodeExistsAsync(string itemCode, CancellationToken cancellationToken);

    void Add(Item item);
}
