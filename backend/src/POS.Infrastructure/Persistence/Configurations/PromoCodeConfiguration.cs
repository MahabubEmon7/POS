using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class PromoCodeConfiguration : IEntityTypeConfiguration<PromoCode>
{
    public void Configure(EntityTypeBuilder<PromoCode> builder)
    {
        builder.ToTable("PromoCodes");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).IsRequired().HasMaxLength(40);
        builder.HasIndex(p => p.Code).IsUnique();

        builder.Property(p => p.DiscountPercent).HasColumnType("decimal(5,2)");
        builder.Property(p => p.MaxDiscountAmount).HasColumnType("decimal(18,2)");
        builder.Property(p => p.MinOrderAmount).HasColumnType("decimal(18,2)");
    }
}
