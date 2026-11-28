using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Items;

/// <summary>Datos para dar de alta un artículo.</summary>
/// <param name="ItemCode">Código único del artículo. No puede modificarse después.</param>
/// <param name="ItemName">Nombre del artículo.</param>
/// <param name="Description">Descripción opcional; si se omite se guarda vacía.</param>
/// <param name="UnitPrice">Precio unitario, mayor o igual a cero.</param>
public sealed record CreateItemRequest(string? ItemCode, string? ItemName, string? Description, decimal? UnitPrice);

/// <summary>Datos modificables de un artículo. El ItemCode no se incluye porque es inmutable.</summary>
/// <param name="ItemName">Nombre del artículo.</param>
/// <param name="Description">Descripción opcional; si se omite se guarda vacía.</param>
/// <param name="UnitPrice">Precio unitario, mayor o igual a cero.</param>
public sealed record UpdateItemRequest(string? ItemName, string? Description, decimal? UnitPrice);

/// <summary>Artículo devuelto por la API.</summary>
public sealed record ItemResponse(
    int Id,
    string ItemCode,
    string ItemName,
    string Description,
    decimal UnitPrice,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

internal static class ItemMappings
{
    public static ItemResponse ToResponse(this Item item) => new(
        item.Id,
        item.ItemCode,
        item.ItemName,
        item.Description,
        item.UnitPrice,
        item.CreatedAtUtc,
        item.UpdatedAtUtc);
}
