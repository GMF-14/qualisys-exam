namespace PortalProveedores.Domain.Entities;

/// <summary>
/// Artículo del catálogo del Portal de Proveedores.
/// </summary>
/// <remarks>
/// Los setters son privados: el estado solo cambia mediante los métodos del dominio,
/// lo que evita, por ejemplo, modificar el <see cref="ItemCode"/> por accidente.
/// </remarks>
public class Item
{
    // Longitudes máximas compartidas por la configuración de EF Core y los validadores,
    // para que la base de datos y la validación de entrada no se contradigan.
    public const int ItemCodeMaxLength = 50;
    public const int ItemNameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    public int Id { get; private set; }

    /// <summary>Código único del artículo. Es inmutable porque las entradas de stock lo referencian (A-06).</summary>
    public string ItemCode { get; private set; } = string.Empty;

    public string ItemName { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    /// <summary>Indica si el artículo fue dado de baja lógica.</summary>
    public bool IsDeleted { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? UpdatedAtUtc { get; private set; }

    public DateTime? DeletedAtUtc { get; private set; }

    /// <summary>Constructor requerido por EF Core para materializar registros.</summary>
    private Item()
    {
    }

    public static Item Create(string itemCode, string itemName, string description, decimal unitPrice, DateTime utcNow)
    {
        return new Item
        {
            ItemCode = itemCode,
            ItemName = itemName,
            Description = description,
            UnitPrice = unitPrice,
            CreatedAtUtc = utcNow,
        };
    }

    public void Update(string itemName, string description, decimal unitPrice, DateTime utcNow)
    {
        ItemName = itemName;
        Description = description;
        UnitPrice = unitPrice;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>
    /// Baja lógica: el registro se conserva para no romper el historial de entradas de stock.
    /// </summary>
    public void MarkAsDeleted(DateTime utcNow)
    {
        IsDeleted = true;
        DeletedAtUtc = utcNow;
    }
}
