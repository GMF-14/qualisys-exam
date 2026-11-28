using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Domain.Entities;
using PortalProveedores.Infrastructure.Persistence;
using PortalProveedores.IntegrationTests.Infrastructure;

namespace PortalProveedores.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class DatabaseTests(ApiFixture fixture)
{
    [Fact]
    public async Task Startup_AppliesAllMigrations()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PortalProveedoresDbContext>();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.Contains(await context.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_InitialCreate"));
    }

    [Fact]
    public async Task UnitOfWork_DuplicateCodeBypassingServiceCheck_ThrowsConflict()
    {
        // Simula dos solicitudes simultáneas que pasan la verificación previa del servicio:
        // el índice único es la garantía final y debe traducirse a 409, no a 500.
        var code = HttpHelpers.UniqueCode("RACE");
        await AddItemAsync(code);

        using var scope = fixture.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        repository.Add(Item.Create(code.ToLowerInvariant(), "Duplicado", "", 1m, DateTime.UtcNow));

        await Assert.ThrowsAsync<ConflictException>(() => unitOfWork.SaveChangesAsync(CancellationToken.None));
    }

    private async Task AddItemAsync(string code)
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        repository.Add(Item.Create(code, "Original", "", 1m, DateTime.UtcNow));
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }
}
