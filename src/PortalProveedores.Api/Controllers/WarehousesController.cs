using Microsoft.AspNetCore.Mvc;
using PortalProveedores.Application.Warehouses;

namespace PortalProveedores.Api.Controllers;

/// <summary>Catálogo de almacenes (solo lectura).</summary>
/// <remarks>Los almacenes se crean con el seeding de EF Core al generar la base de datos.</remarks>
[ApiController]
[Route("api/warehouses")]
[Produces("application/json")]
// Cualquier endpoint puede terminar en un error inesperado; se documenta una sola vez por controlador.
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public sealed class WarehousesController(IWarehouseService warehouseService) : ControllerBase
{
    /// <summary>Obtiene la lista de almacenes.</summary>
    /// <response code="200">Almacenes ordenados por código.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WarehouseResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WarehouseResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await warehouseService.ListAsync(cancellationToken));

    /// <summary>Obtiene un almacén por su Id.</summary>
    /// <param name="id">Identificador interno del almacén.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="200">El almacén solicitado.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<WarehouseResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<WarehouseResponse>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await warehouseService.GetByIdAsync(id, cancellationToken));
}
