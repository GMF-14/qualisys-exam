namespace PortalProveedores.Application.Warehouses;

/// <summary>Consultas del catálogo de almacenes (solo lectura).</summary>
public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseResponse>> ListAsync(CancellationToken cancellationToken);

    Task<WarehouseResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
}
