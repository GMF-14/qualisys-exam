using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Infrastructure.Persistence.Configurations;

public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Items");
        builder.HasKey(item => item.Id);

        builder.Property(item => item.ItemCode).HasMaxLength(Item.ItemCodeMaxLength).IsRequired();
        builder.Property(item => item.ItemName).HasMaxLength(Item.ItemNameMaxLength).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(Item.DescriptionMaxLength).IsRequired();
        builder.Property(item => item.UnitPrice).HasPrecision(18, 4);

        // El índice no tiene filtro: incluye los artículos dados de baja para que su código
        // no pueda reutilizarse y el historial de entradas no se mezcle (A-03).
        builder.HasIndex(item => item.ItemCode).IsUnique();

        // Baja lógica: las consultas normales solo ven artículos activos. Los casos que
        // necesitan los inactivos (unicidad, historial) usan IgnoreQueryFilters explícitamente.
        builder.HasQueryFilter(item => !item.IsDeleted);
    }
}
