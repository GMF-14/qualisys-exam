using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Infrastructure.Persistence.Configurations;

public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses");
        builder.HasKey(warehouse => warehouse.Id);

        builder.Property(warehouse => warehouse.WhsCode).HasMaxLength(Warehouse.WhsCodeMaxLength).IsRequired();
        builder.Property(warehouse => warehouse.WhsName).HasMaxLength(Warehouse.WhsNameMaxLength).IsRequired();

        builder.HasIndex(warehouse => warehouse.WhsCode).IsUnique();

        // Seeding de EF Core exigido por el enunciado (sección 2.2). Con HasData los registros
        // quedan dentro de la migración, así que Update-Database crea el catálogo sin pasos
        // adicionales. Los Id son fijos porque HasData los necesita para detectar cambios.
        builder.HasData(
            Warehouse.Create(1, "ALM01", "Almacén General"),
            Warehouse.Create(2, "ALM02", "Materia Prima"),
            Warehouse.Create(3, "ALM03", "Producto Terminado"));
    }
}
