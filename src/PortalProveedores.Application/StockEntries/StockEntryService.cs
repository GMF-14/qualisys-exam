using FluentValidation;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Application.Common.Time;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.StockEntries;

public sealed class StockEntryService(
    IStockEntryRepository stockEntries,
    IItemRepository items,
    IWarehouseRepository warehouses,
    IUnitOfWork unitOfWork,
    IBusinessClock clock,
    IValidator<CreateStockEntryRequest> validator) : IStockEntryService
{
    public async Task<StockEntryResponse> CreateAsync(CreateStockEntryRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        // Los códigos llegan en el cuerpo de la solicitud: si no existen, el error es de la
        // solicitud (400) y no un recurso de la URL inexistente (404). Un artículo dado de
        // baja no admite nuevas entradas (A-04), por eso se busca solo entre los activos.
        var item = await items.GetByCodeAsync(request.ItemCode!, cancellationToken)
            ?? throw new BusinessRuleException($"El artículo '{request.ItemCode}' no existe o fue dado de baja.");

        var warehouse = await warehouses.GetByCodeAsync(request.WhsCode!, cancellationToken)
            ?? throw new BusinessRuleException($"El almacén '{request.WhsCode}' no existe.");

        var entry = StockEntry.Register(
            item,
            warehouse,
            request.Quantity!.Value,
            request.Tag,
            clock.UtcNow,
            clock.BusinessToday);

        stockEntries.Add(entry);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.ToResponse();
    }

    public async Task<StockEntryResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entry = await stockEntries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("la entrada de mercancía", id);

        return entry.ToResponse();
    }
}
