using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Configurations;

public class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ToTable("ProductBarcodes");
        builder.HasKey(pb => pb.Id);

        builder.Property(pb => pb.Barcode).IsRequired().HasMaxLength(64);
        builder.HasIndex(pb => pb.Barcode).IsUnique();

        builder.HasOne(pb => pb.Product)
            .WithMany(p => p.Barcodes)
            .HasForeignKey(pb => pb.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
