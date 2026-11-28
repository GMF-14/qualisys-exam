using FluentValidation;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Items;
using PortalProveedores.UnitTests.Fakes;

namespace PortalProveedores.UnitTests.Application.Services;

public class ItemServiceTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 18, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryItemRepository _items = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ItemService _service;

    public ItemServiceTests()
    {
        _service = new ItemService(
            _items,
            _unitOfWork,
            new FixedBusinessClock(Now, DateOnly.FromDateTime(Now)),
            new CreateItemRequestValidator(),
            new UpdateItemRequestValidator());
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesAndReturnsItem()
    {
        var response = await _service.CreateAsync(
            new CreateItemRequest("ART-001", "  Tornillo  ", null, 12.5m), CancellationToken.None);

        Assert.Equal("ART-001", response.ItemCode);
        Assert.Equal("Tornillo", response.ItemName);
        Assert.Equal(string.Empty, response.Description);
        Assert.Equal(Now, response.CreatedAtUtc);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAsync_CodeAlreadyUsed_ThrowsConflict(bool existingIsDeleted)
    {
        // Un código de un artículo dado de baja tampoco puede reutilizarse (A-03).
        _items.Seed("ART-001", deleted: existingIsDeleted);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new CreateItemRequest("art-001", "Otro", null, 1m), CancellationToken.None));

        Assert.Equal(0, _items.AddCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CreateAsync_InvalidRequest_ThrowsValidationBeforeTouchingRepository()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.CreateAsync(new CreateItemRequest("", "", null, -1m), CancellationToken.None));

        Assert.Equal(0, _items.AddCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_ExistingItem_UpdatesFieldsButKeepsCode()
    {
        var item = _items.Seed("ART-001");

        var response = await _service.UpdateAsync(
            item.Id, new UpdateItemRequest("Nuevo nombre", "Nueva descripción", 99m), CancellationToken.None);

        Assert.Equal("ART-001", response.ItemCode);
        Assert.Equal("Nuevo nombre", response.ItemName);
        Assert.Equal(99m, response.UnitPrice);
        Assert.Equal(Now, response.UpdatedAtUtc);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_MissingItem_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(42, new UpdateItemRequest("Nombre", null, 1m), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_ExistingItem_MarksAsDeleted()
    {
        var item = _items.Seed("ART-001");

        await _service.DeleteAsync(item.Id, CancellationToken.None);

        Assert.True(item.IsDeleted);
        Assert.Equal(Now, item.DeletedAtUtc);
        Assert.Equal(1, _unitOfWork.SaveCalls);
        Assert.Empty(await _service.ListAsync(CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_AlreadyDeletedItem_ThrowsNotFound()
    {
        var item = _items.Seed("ART-001", deleted: true);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(item.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_DeletedItem_ThrowsNotFound()
    {
        var item = _items.Seed("ART-001", deleted: true);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(item.Id, CancellationToken.None));
    }
}
