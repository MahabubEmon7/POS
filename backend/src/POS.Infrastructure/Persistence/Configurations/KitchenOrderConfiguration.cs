using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class KitchenOrderConfiguration : IEntityTypeConfiguration<KitchenOrder>
{
    public void Configure(EntityTypeBuilder<KitchenOrder> builder)
    {
        builder.ToTable("KitchenOrders");
        builder.HasKey(k => k.Id);

        builder.Property(k => k.OrderNumber).IsRequired().HasMaxLength(40);
        builder.HasIndex(k => k.OrderNumber).IsUnique();

        builder.Property(k => k.TableNumber).IsRequired().HasMaxLength(40);
        builder.Property(k => k.Notes).HasMaxLength(500);
        builder.Property(k => k.ItemsJson).IsRequired();
        builder.Property(k => k.CreatedByName).IsRequired().HasMaxLength(120);

        builder.HasOne(k => k.Branch)
            .WithMany()
            .HasForeignKey(k => k.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
