using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class CustomerDuePaymentConfiguration : IEntityTypeConfiguration<CustomerDuePayment>
{
    public void Configure(EntityTypeBuilder<CustomerDuePayment> builder)
    {
        builder.ToTable("CustomerDuePayments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Amount).HasColumnType("decimal(18,2)");
        builder.Property(p => p.Reference).HasMaxLength(100);
        builder.Property(p => p.Notes).HasMaxLength(300);

        builder.HasOne(p => p.Customer)
            .WithMany(c => c.DuePayments)
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Branch)
            .WithMany()
            .HasForeignKey(p => p.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.CollectedByUser)
            .WithMany()
            .HasForeignKey(p => p.CollectedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
