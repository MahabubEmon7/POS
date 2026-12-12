using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> builder)
    {
        builder.ToTable("SalesInvoices");
        builder.HasKey(si => si.Id);

        builder.Property(si => si.InvoiceNumber).IsRequired().HasMaxLength(40);
        builder.HasIndex(si => si.InvoiceNumber).IsUnique();

        builder.Property(si => si.CustomerName).HasMaxLength(120);
        builder.Property(si => si.CustomerPhone).HasMaxLength(30);
        builder.Property(si => si.Notes).HasMaxLength(500);

        builder.Property(si => si.SubTotal).HasColumnType("decimal(18,2)");
        builder.Property(si => si.DiscountAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.TaxAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.TotalAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.PaidAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.DueAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.ChangeAmount).HasColumnType("decimal(18,2)");
        builder.Property(si => si.PromoCode).HasMaxLength(40);
        builder.Property(si => si.LoyaltyPointsEarned).HasColumnType("decimal(18,2)");
        builder.Property(si => si.LoyaltyPointsRedeemed).HasColumnType("decimal(18,2)");

        builder.HasOne(si => si.Customer)
            .WithMany()
            .HasForeignKey(si => si.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(si => si.Shift)
            .WithMany(s => s.SalesInvoices)
            .HasForeignKey(si => si.ShiftId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(si => si.Branch)
            .WithMany()
            .HasForeignKey(si => si.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(si => si.CashierUser)
            .WithMany()
            .HasForeignKey(si => si.CashierUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
