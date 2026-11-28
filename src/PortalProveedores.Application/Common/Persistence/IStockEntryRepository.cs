using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Common.Persistence;

/// <summary>Acceso a datos de entradas de mercancía.</summary>
public interface IStockEntryRepository
{
    /// <summary>
    /// Obtiene una entrada con su artículo y almacén. Debe incluir la entrada aunque el
    /// artículo se haya dado de baja después: el historial no desaparece.
    /// </summary>
    Task<StockEntry?> GetByIdAsync(int id, CancellationToken cancellationToken);

    void Add(StockEntry stockEntry);
}
