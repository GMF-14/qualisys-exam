using Microsoft.AspNetCore.Mvc;
using PortalProveedores.Application.Items;

namespace PortalProveedores.Api.Controllers;

/// <summary>Catálogo de artículos.</summary>
/// <remarks>
/// Los controladores solo traducen HTTP ↔ casos de uso: la validación y las reglas viven
/// en la capa de aplicación, y los errores los convierte el manejador global en ProblemDetails.
/// </remarks>
[ApiController]
[Route("api/items")]
[Produces("application/json")]
// Cualquier endpoint puede terminar en un error inesperado; se documenta una sola vez por controlador.
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public sealed class ItemsController(IItemService itemService) : ControllerBase
{
    /// <summary>Obtiene la lista de artículos activos.</summary>
    /// <response code="200">Artículos activos ordenados por código. Los dados de baja no se incluyen.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await itemService.ListAsync(cancellationToken));

    /// <summary>Obtiene un artículo activo por su Id.</summary>
    /// <param name="id">Identificador interno del artículo.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="200">El artículo solicitado.</response>
    /// <response code="404">No existe o fue dado de baja.</response>
    [HttpGet("{id:int}", Name = nameof(GetItemById))]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ItemResponse>> GetItemById(int id, CancellationToken cancellationToken) =>
        Ok(await itemService.GetByIdAsync(id, cancellationToken));

    /// <summary>Da de alta un artículo.</summary>
    /// <param name="request">Datos del artículo. El ItemCode debe ser único, incluso respecto a artículos dados de baja.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="201">Artículo creado; el encabezado Location apunta a su consulta por Id.</response>
    /// <response code="400">Datos inválidos (campos obligatorios, longitudes o precio negativo).</response>
    /// <response code="409">Ya existe un artículo con el mismo ItemCode.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ItemResponse>> Create(CreateItemRequest request, CancellationToken cancellationToken)
    {
        var item = await itemService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetItemById), new { id = item.Id }, item);
    }

    /// <summary>Modifica el nombre, la descripción y el precio de un artículo activo.</summary>
    /// <param name="id">Identificador interno del artículo.</param>
    /// <param name="request">Nuevos datos. El ItemCode no se puede modificar.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="200">Artículo actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe o fue dado de baja.</response>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ItemResponse>> Update(
        int id,
        UpdateItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await itemService.UpdateAsync(id, request, cancellationToken));

    /// <summary>Da de baja un artículo (baja lógica).</summary>
    /// <remarks>
    /// El registro se conserva para no perder el historial de entradas de mercancía, pero deja
    /// de aparecer en el catálogo y ya no admite nuevas entradas. Su código no puede reutilizarse.
    /// </remarks>
    /// <param name="id">Identificador interno del artículo.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="204">Artículo dado de baja.</response>
    /// <response code="404">No existe o ya fue dado de baja.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await itemService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
