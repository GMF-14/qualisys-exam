using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Warehouses;

/// <summary>Almacén devuelto por la API.</summary>
public sealed record WarehouseResponse(int Id, string WhsCode, string WhsName);

internal static class WarehouseMappings
{
    public static WarehouseResponse ToResponse(this Warehouse warehouse) =>
        new(warehouse.Id, warehouse.WhsCode, warehouse.WhsName);
}
