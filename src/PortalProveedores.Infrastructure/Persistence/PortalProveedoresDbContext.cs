using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PortalProveedores.Application.Common.Exceptions;
using PortalProveedores.Application.Common.Persistence;
using PortalProveedores.Domain.Entities;
using PortalProveedores.Infrastructure.Persistence.Converters;

namespace PortalProveedores.Infrastructure.Persistence;

/// <summary>
/// Contexto de EF Core del Portal de Proveedores. También actúa como Unit of Work:
/// el DbContext ya agrupa los cambios de todos los repositorios en una sola transacción,
/// por lo que no se necesita otra clase envolvente.
/// </summary>
public sealed class PortalProveedoresDbContext(DbContextOptions<PortalProveedoresDbContext> options)
    : DbContext(options), IUnitOfWork
{
    // Números de error de SQL Server por violación de índice único (2601) o de restricción UNIQUE/PK (2627).
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public DbSet<Item> Items => Set<Item>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<StockEntry> StockEntries => Set<StockEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PortalProveedoresDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Aplica a DateTime y DateTime? de todas las entidades (ver UtcDateTimeConverter).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>
    /// Guarda los cambios y traduce las violaciones de unicidad a <see cref="ConflictException"/>.
    /// </summary>
    /// <remarks>
    /// El servicio verifica antes si el código existe, pero dos solicitudes simultáneas pueden
    /// pasar esa verificación. El índice único es la garantía final; aquí se convierte su error
    /// en un 409 en lugar de un 500.
    /// </remarks>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException
                                           {
                                               Number: UniqueIndexViolation or UniqueConstraintViolation,
                                           })
        {
            throw new ConflictException("Ya existe un registro con el mismo código.");
        }
    }
}
