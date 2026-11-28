using FluentValidation;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.StockEntries;
using PortalProveedores.UnitTests.Fakes;

namespace PortalProveedores.UnitTests.Application.Services;

public class StockEntryServiceTests
{
    // Instante UTC que ya es día 29, mientras que la fecha de negocio sigue siendo el 28:
    // el lote debe usar la fecha de negocio, no la fecha UTC.
    private static readonly DateTime UtcNow = new(2026, 11, 29, 5, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly BusinessToday = new(2026, 11, 28);

    private readonly InMemoryItemRepository _items = new();
    private readonly InMemoryWarehouseRepository _warehouses = new();
    private readonly InMemoryStockEntryRepository _entries = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly StockEntryService _service;

    public StockEntryServiceTests()
    {
        _service = new StockEntryService(
            _entries,
            _items,
            _warehouses,
            _unitOfWork,
            new FixedBusinessClock(UtcNow, BusinessToday),
            new CreateStockEntryRequestValidator());
    }

    [Theory]
    [InlineData("PROV2024AB12", "ALM01-20261128-AB12")]
    [InlineData("ABC", "ALM01-20261128-0000")]
    [InlineData(null, "ALM01-20261128-0000")]
    public async Task CreateAsync_ValidRequest_GeneratesBatchNumberWithBusinessDate(string? tag, string expected)
    {
        _items.Seed("ART-001");

        var response = await _service.CreateAsync(
            new CreateStockEntryRequest("ART-001", "ALM01", 5m, tag), CancellationToken.None);

        Assert.Equal(expected, response.BatchNumber);
        Assert.Equal(UtcNow, response.CreatedAtUtc);
        Assert.Single(_entries.Entries);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CreateAsync_WhitespaceTag_StoresNullTag()
    {
        _items.Seed("ART-001");

        var response = await _service.CreateAsync(
            new CreateStockEntryRequest("ART-001", "ALM02", 1m, "   "), CancellationToken.None);

        Assert.Null(response.Tag);
        Assert.Equal("ALM02-20261128-0000", response.BatchNumber);
    }

    [Fact]
    public async Task CreateAsync_UnknownItem_ThrowsBusinessRule()
    {
        await AssertRejectedAsync(new CreateStockEntryRequest("NOPE", "ALM01", 1m, null));
    }

    [Fact]
    public async Task CreateAsync_DeletedItem_ThrowsBusinessRule()
    {
        _items.Seed("ART-001", deleted: true);

        await AssertRejectedAsync(new CreateStockEntryRequest("ART-001", "ALM01", 1m, null));
    }

    [Fact]
    public async Task CreateAsync_UnknownWarehouse_ThrowsBusinessRule()
    {
        _items.Seed("ART-001");

        await AssertRejectedAsync(new CreateStockEntryRequest("ART-001", "ZZZ", 1m, null));
    }

    [Fact]
    public async Task CreateAsync_InvalidRequest_ThrowsValidationBeforeLookups()
    {
        _items.Seed("ART-001");

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.CreateAsync(new CreateStockEntryRequest("ART-001", "ALM01", 0m, "AB-12"), CancellationToken.None));

        Assert.Empty(_entries.Entries);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task GetByIdAsync_MissingEntry_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(7, CancellationToken.None));
    }

    private async Task AssertRejectedAsync(CreateStockEntryRequest request)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request, CancellationToken.None));

        Assert.Empty(_entries.Entries);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }
}
