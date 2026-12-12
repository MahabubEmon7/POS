using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(180);
        builder.Property(p => p.Sku).IsRequired().HasMaxLength(64);
        builder.Property(p => p.PrimaryBarcode).IsRequired().HasMaxLength(64);
        builder.Property(p => p.Description).HasMaxLength(500);

        builder.Property(p => p.CostPrice).HasColumnType("decimal(18,2)");
        builder.Property(p => p.SellingPrice).HasColumnType("decimal(18,2)");
        builder.Property(p => p.TaxRatePercent).HasColumnType("decimal(5,2)");
        builder.Property(p => p.StockQuantity).HasColumnType("decimal(18,3)");
        builder.Property(p => p.ReorderLevel).HasColumnType("decimal(18,3)");
        builder.Property(p => p.BatchNumber).HasMaxLength(64);

        builder.Property(p => p.RowVersion).IsRowVersion();

        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasIndex(p => p.PrimaryBarcode).IsUnique();

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Unit)
            .WithMany(u => u.Products)
            .HasForeignKey(p => p.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
