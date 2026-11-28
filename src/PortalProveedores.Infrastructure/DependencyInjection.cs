using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Infrastructure.Persistence;
using PortalProveedores.Infrastructure.Repositories;

namespace PortalProveedores.Infrastructure;

/// <summary>Registro de la capa de infraestructura (EF Core, SQL Server y repositorios).</summary>
public static class DependencyInjection
{
    /// <summary>Nombre de la cadena de conexión en la sección <c>ConnectionStrings</c>.</summary>
    public const string ConnectionStringName = "PortalProveedores";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"No se configuró la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'. " +
                $"Defínala en appsettings.json o en la variable de entorno ConnectionStrings__{ConnectionStringName}.");
        }

        services.AddDbContext<PortalProveedoresDbContext>(options => options
            // Los reintentos absorben fallos transitorios, como un SQL Server en Docker
            // que todavía está terminando de arrancar.
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
            // EF Core advierte que Item tiene filtro de baja lógica y es el extremo requerido de
            // StockEntry: una consulta de entradas con Include(Item) ocultaría las de artículos
            // dados de baja. No se replica el filtro en StockEntry a propósito, porque el historial
            // debe seguir visible; la única consulta que carga esa relación
            // (StockEntryRepository.GetByIdAsync) usa IgnoreQueryFilters.
            .ConfigureWarnings(warnings => warnings.Ignore(
                CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

        // Se resuelve la misma instancia con alcance (scoped) del DbContext, de modo que los
        // repositorios y la Unit of Work de una solicitud comparten los mismos cambios pendientes.
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PortalProveedoresDbContext>());

        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IStockEntryRepository, StockEntryRepository>();

        return services;
    }

    /// <summary>
    /// Aplica las migraciones pendientes. Es opcional (Docker); el camino documentado sigue
    /// siendo <c>Update-Database</c> / <c>dotnet ef database update</c>. Nunca se usa
    /// <c>EnsureCreated</c>, porque omite las migraciones.
    /// </summary>
    public static async Task ApplyDatabaseMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PortalProveedoresDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }
}
