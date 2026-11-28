using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.StockEntries;

/// <summary>Datos para registrar una entrada de mercancía.</summary>
/// <param name="ItemCode">Código de un artículo activo.</param>
/// <param name="WhsCode">Código de un almacén existente.</param>
/// <param name="Quantity">Cantidad recibida, mayor a cero.</param>
/// <param name="Tag">TAG alfanumérico opcional (máximo 50 caracteres). Sus últimos 4 caracteres forman parte del lote.</param>
public sealed record CreateStockEntryRequest(string? ItemCode, string? WhsCode, decimal? Quantity, string? Tag = null);

/// <summary>Entrada de mercancía registrada, con el lote generado.</summary>
public sealed record StockEntryResponse(
    int Id,
    string ItemCode,
    string WhsCode,
    decimal Quantity,
    string? Tag,
    string BatchNumber,
    DateTime CreatedAtUtc);

internal static class StockEntryMappings
{
    public static StockEntryResponse ToResponse(this StockEntry entry) => new(
        entry.Id,
        entry.Item.ItemCode,
        entry.Warehouse.WhsCode,
        entry.Quantity,
        entry.Tag,
        entry.BatchNumber,
        entry.CreatedAtUtc);
}
