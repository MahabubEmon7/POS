using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Tracks per-branch inventory quantity and reorder threshold for each product.
/// </summary>
public class BranchStock : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal StockQuantity { get; set; }
    public decimal ReorderLevel { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
