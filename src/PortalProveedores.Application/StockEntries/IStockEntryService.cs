namespace PortalProveedores.Application.StockEntries;

/// <summary>Casos de uso de la captura de entradas de mercancía.</summary>
public interface IStockEntryService
{
    /// <summary>Registra la entrada y genera su número de lote.</summary>
    Task<StockEntryResponse> CreateAsync(CreateStockEntryRequest request, CancellationToken cancellationToken);

    Task<StockEntryResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
}
