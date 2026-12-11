using POS.Domain.Common;

namespace POS.Domain.Entities;

public class ProductBarcode : BaseEntity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string Barcode { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
