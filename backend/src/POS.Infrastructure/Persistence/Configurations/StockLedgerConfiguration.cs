using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class StockLedgerConfiguration : IEntityTypeConfiguration<StockLedger>
{
    public void Configure(EntityTypeBuilder<StockLedger> builder)
    {
        builder.ToTable("StockLedgers");
        builder.HasKey(sl => sl.Id);

        builder.Property(sl => sl.QuantityChange).HasColumnType("decimal(18,3)");
        builder.Property(sl => sl.BalanceAfter).HasColumnType("decimal(18,3)");
        builder.Property(sl => sl.UnitCost).HasColumnType("decimal(18,2)");
        builder.Property(sl => sl.ReferenceType).IsRequired().HasMaxLength(50);
        builder.Property(sl => sl.ReferenceNumber).HasMaxLength(64);
        builder.Property(sl => sl.Notes).HasMaxLength(500);

        builder.HasIndex(sl => new { sl.ProductId, sl.CreatedAtUtc });

        builder.HasOne(sl => sl.Product)
            .WithMany()
            .HasForeignKey(sl => sl.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sl => sl.Branch)
            .WithMany()
            .HasForeignKey(sl => sl.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sl => sl.CreatedByUser)
            .WithMany()
            .HasForeignKey(sl => sl.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
