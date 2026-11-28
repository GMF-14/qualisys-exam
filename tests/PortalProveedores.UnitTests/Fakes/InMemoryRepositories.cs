using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Application.Common.Time;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.UnitTests.Fakes;

// Dobles de prueba escritos a mano: imitan el comportamiento relevante de la infraestructura
// (filtro de baja lógica, comparación de códigos sin distinguir mayúsculas como la collation
// por defecto de SQL Server) sin depender de una biblioteca de mocks.

internal sealed class InMemoryItemRepository : IItemRepository
{
    private int _nextId = 1;

    public List<Item> Items { get; } = [];

    public int AddCalls { get; private set; }

    public Item Seed(string code, bool deleted = false)
    {
        var item = Item.Create(code, $"Artículo {code}", "", 1m, DateTime.UtcNow);
        Add(item);
        if (deleted)
        {
            item.MarkAsDeleted(DateTime.UtcNow);
        }

        AddCalls = 0;
        return item;
    }

    public Task<IReadOnlyList<Item>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Item>>(Items.Where(i => !i.IsDeleted).ToList());

    public Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(i => i.Id == id && !i.IsDeleted));

    public Task<Item?> GetByCodeAsync(string itemCode, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(i => SameCode(i.ItemCode, itemCode) && !i.IsDeleted));

    public Task<bool> CodeExistsAsync(string itemCode, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Any(i => SameCode(i.ItemCode, itemCode)));

    public void Add(Item item)
    {
        // EF Core asigna el Id al guardar; aquí se simula para poder consultar por Id.
        typeof(Item).GetProperty(nameof(Item.Id))!.SetValue(item, _nextId++);
        Items.Add(item);
        AddCalls++;
    }

    private static bool SameCode(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

internal sealed class InMemoryWarehouseRepository : IWarehouseRepository
{
    public List<Warehouse> Warehouses { get; } =
    [
        Warehouse.Create(1, "ALM01", "Almacén General"),
        Warehouse.Create(2, "ALM02", "Materia Prima"),
    ];

    public Task<IReadOnlyList<Warehouse>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Warehouse>>(Warehouses);

    public Task<Warehouse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Warehouses.FirstOrDefault(w => w.Id == id));

    public Task<Warehouse?> GetByCodeAsync(string whsCode, CancellationToken cancellationToken) =>
        Task.FromResult(Warehouses.FirstOrDefault(w => string.Equals(w.WhsCode, whsCode, StringComparison.OrdinalIgnoreCase)));
}

internal sealed class InMemoryStockEntryRepository : IStockEntryRepository
{
    public List<StockEntry> Entries { get; } = [];

    public Task<StockEntry?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Entries.FirstOrDefault(e => e.Id == id));

    public void Add(StockEntry stockEntry) => Entries.Add(stockEntry);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCalls { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class FixedBusinessClock(DateTime utcNow, DateOnly businessToday) : IBusinessClock
{
    public DateTime UtcNow { get; } = utcNow;

    public DateOnly BusinessToday { get; } = businessToday;
}
