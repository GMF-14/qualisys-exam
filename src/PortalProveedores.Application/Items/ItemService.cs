using FluentValidation;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Application.Common.Time;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Items;

public sealed class ItemService(
    IItemRepository items,
    IUnitOfWork unitOfWork,
    IBusinessClock clock,
    IValidator<CreateItemRequest> createValidator,
    IValidator<UpdateItemRequest> updateValidator) : IItemService
{
    private const string ResourceName = "el artículo";

    public async Task<IReadOnlyList<ItemResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var result = await items.ListAsync(cancellationToken);
        return result.Select(item => item.ToResponse()).ToList();
    }

    public async Task<ItemResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var item = await GetExistingAsync(id, cancellationToken);
        return item.ToResponse();
    }

    public async Task<ItemResponse> CreateAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        // Comprobación previa para dar un mensaje claro. El índice único de la base de datos
        // sigue siendo la garantía final ante solicitudes simultáneas (ver IUnitOfWork).
        if (await items.CodeExistsAsync(request.ItemCode!, cancellationToken))
        {
            throw new ConflictException($"Ya existe un artículo con el código '{request.ItemCode}'.");
        }

        var item = Item.Create(
            request.ItemCode!,
            request.ItemName!.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.UnitPrice!.Value,
            clock.UtcNow);

        items.Add(item);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item.ToResponse();
    }

    public async Task<ItemResponse> UpdateAsync(int id, UpdateItemRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var item = await GetExistingAsync(id, cancellationToken);
        item.Update(
            request.ItemName!.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.UnitPrice!.Value,
            clock.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var item = await GetExistingAsync(id, cancellationToken);
        item.MarkAsDeleted(clock.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Los artículos dados de baja se tratan como inexistentes (404).</summary>
    private async Task<Item> GetExistingAsync(int id, CancellationToken cancellationToken) =>
        await items.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(ResourceName, id);
}
