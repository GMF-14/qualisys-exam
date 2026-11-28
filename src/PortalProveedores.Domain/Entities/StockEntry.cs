using PortalProveedores.Domain.Services;

namespace PortalProveedores.Domain.Entities;

/// <summary>
/// Entrada de mercancía registrada en un almacén.
/// </summary>
public class StockEntry
{
    public const int TagMaxLength = 50;

    /// <summary>
    /// Longitud máxima del lote: código de almacén + "-" + fecha (8) + "-" + sufijo del TAG.
    /// </summary>
    public const int BatchNumberMaxLength =
        Warehouse.WhsCodeMaxLength + 1 + 8 + 1 + BatchNumberGenerator.TagSuffixLength;

    public int Id { get; private set; }

    public int ItemId { get; private set; }

    public Item Item { get; private set; } = null!;

    public int WarehouseId { get; private set; }

    public Warehouse Warehouse { get; private set; } = null!;

    public decimal Quantity { get; private set; }

    /// <summary>TAG opcional, guardado ya normalizado (sin espacios extremos) o nulo.</summary>
    public string? Tag { get; private set; }

    /// <summary>Lote interno generado automáticamente. No es único: agrupa entradas (A-05).</summary>
    public string BatchNumber { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Constructor requerido por EF Core para materializar registros.</summary>
    private StockEntry()
    {
    }

    /// <summary>
    /// Registra una entrada y genera su lote.
    /// </summary>
    /// <param name="item">Artículo activo que entra al almacén.</param>
    /// <param name="warehouse">Almacén destino.</param>
    /// <param name="quantity">Cantidad recibida.</param>
    /// <param name="tag">TAG opcional.</param>
    /// <param name="utcNow">Momento del registro, en UTC, para la auditoría.</param>
    /// <param name="businessDate">Fecha del registro en la zona horaria del negocio, usada en el lote (A-01).</param>
    public static StockEntry Register(
        Item item,
        Warehouse warehouse,
        decimal quantity,
        string? tag,
        DateTime utcNow,
        DateOnly businessDate)
    {
        var normalizedTag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();

        return new StockEntry
        {
            ItemId = item.Id,
            Item = item,
            WarehouseId = warehouse.Id,
            Warehouse = warehouse,
            Quantity = quantity,
            Tag = normalizedTag,
            BatchNumber = BatchNumberGenerator.Generate(warehouse.WhsCode, businessDate, normalizedTag),
            CreatedAtUtc = utcNow,
        };
    }
}
