using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Infrastructure.Persistence.Configurations;

public sealed class StockEntryConfiguration : IEntityTypeConfiguration<StockEntry>
{
    public void Configure(EntityTypeBuilder<StockEntry> builder)
    {
        builder.ToTable("StockEntries");
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Quantity).HasPrecision(18, 4);
        builder.Property(entry => entry.Tag).HasMaxLength(StockEntry.TagMaxLength);
        builder.Property(entry => entry.BatchNumber).HasMaxLength(StockEntry.BatchNumberMaxLength).IsRequired();

        // Restrict: un artículo o almacén con entradas registradas no puede borrarse
        // físicamente. Los artículos solo se dan de baja lógica, así que el historial se conserva.
        builder.HasOne(entry => entry.Item)
            .WithMany()
            .HasForeignKey(entry => entry.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(entry => entry.Warehouse)
            .WithMany()
            .HasForeignKey(entry => entry.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Índice no único: un lote agrupa varias entradas del mismo almacén, día y sufijo de TAG (A-05).
        builder.HasIndex(entry => entry.BatchNumber);
    }
}
