using POS.Domain.Common;

namespace POS.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string PrimaryBarcode { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public Guid UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal TaxRatePercent { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Optimistic concurrency token for safe stock updates.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
}
