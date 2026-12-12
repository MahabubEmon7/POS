using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturn>
{
    public void Configure(EntityTypeBuilder<SalesReturn> builder)
    {
        builder.ToTable("SalesReturns");
        builder.HasKey(sr => sr.Id);

        builder.Property(sr => sr.ReturnNumber).IsRequired().HasMaxLength(40);
        builder.HasIndex(sr => sr.ReturnNumber).IsUnique();

        builder.Property(sr => sr.Reason).IsRequired().HasMaxLength(300);
        builder.Property(sr => sr.TotalRefundAmount).HasColumnType("decimal(18,2)");

        builder.HasOne(sr => sr.SalesInvoice)
            .WithMany()
            .HasForeignKey(sr => sr.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.Branch)
            .WithMany()
            .HasForeignKey(sr => sr.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.ProcessedByUser)
            .WithMany()
            .HasForeignKey(sr => sr.ProcessedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
