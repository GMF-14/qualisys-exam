using Microsoft.AspNetCore.Mvc;
using PortalProveedores.Application.StockEntries;

namespace PortalProveedores.Api.Controllers;

/// <summary>Captura de entradas de mercancía.</summary>
[ApiController]
[Route("api/stock-entries")]
[Produces("application/json")]
// Cualquier endpoint puede terminar en un error inesperado; se documenta una sola vez por controlador.
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public sealed class StockEntriesController(IStockEntryService stockEntryService) : ControllerBase
{
    /// <summary>Registra una entrada de mercancía y genera su número de lote.</summary>
    /// <remarks>
    /// El lote (BatchNumber) se genera automáticamente con el formato
    /// <c>[WhsCode]-[yyyyMMdd]-[últimos 4 caracteres del TAG]</c>. Si el TAG se omite, está vacío
    /// o tiene menos de 4 caracteres, la última sección es <c>0000</c>. La fecha corresponde al
    /// día del registro en la zona horaria del negocio (configurable; America/Hermosillo por defecto).
    ///
    /// Ejemplo: WhsCode <c>ALM01</c>, TAG <c>PROV2024AB12</c>, registrada el 28/11/2026 →
    /// <c>ALM01-20261128-AB12</c>.
    /// </remarks>
    /// <param name="request">Artículo, almacén, cantidad y TAG opcional.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="201">Entrada registrada, con el lote generado.</response>
    /// <response code="400">Datos inválidos, artículo inexistente o dado de baja, o almacén inexistente.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<StockEntryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<StockEntryResponse>> Create(
        CreateStockEntryRequest request,
        CancellationToken cancellationToken)
    {
        var entry = await stockEntryService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetStockEntryById), new { id = entry.Id }, entry);
    }

    /// <summary>Obtiene una entrada de mercancía registrada.</summary>
    /// <param name="id">Identificador interno de la entrada.</param>
    /// <param name="cancellationToken">Token de cancelación de la solicitud.</param>
    /// <response code="200">La entrada solicitada, incluso si su artículo se dio de baja después.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:int}", Name = nameof(GetStockEntryById))]
    [ProducesResponseType<StockEntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<StockEntryResponse>> GetStockEntryById(int id, CancellationToken cancellationToken) =>
        Ok(await stockEntryService.GetByIdAsync(id, cancellationToken));
}
