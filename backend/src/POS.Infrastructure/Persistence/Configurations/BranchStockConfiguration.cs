using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class BranchStockConfiguration : IEntityTypeConfiguration<BranchStock>
{
    public void Configure(EntityTypeBuilder<BranchStock> builder)
    {
        builder.ToTable("BranchStocks");
        builder.HasKey(bs => bs.Id);

        builder.Property(bs => bs.StockQuantity).HasColumnType("decimal(18,3)");
        builder.Property(bs => bs.ReorderLevel).HasColumnType("decimal(18,3)");
        builder.Property(bs => bs.RowVersion).IsRowVersion();

        builder.HasIndex(bs => new { bs.BranchId, bs.ProductId }).IsUnique();

        builder.HasOne(bs => bs.Branch)
            .WithMany()
            .HasForeignKey(bs => bs.BranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bs => bs.Product)
            .WithMany()
            .HasForeignKey(bs => bs.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
