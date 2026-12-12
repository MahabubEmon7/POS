using POS.Domain.Common;

namespace POS.Domain.Entities;

public class SalesReturn : BaseEntity
{
    public string ReturnNumber { get; set; } = string.Empty;

    public Guid SalesInvoiceId { get; set; }
    public SalesInvoice SalesInvoice { get; set; } = null!;

    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public Guid ProcessedByUserId { get; set; }
    public User ProcessedByUser { get; set; } = null!;

    public string Reason { get; set; } = string.Empty;
    public decimal TotalRefundAmount { get; set; }
    public DateTime ReturnedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<SalesReturnItem> Items { get; set; } = new List<SalesReturnItem>();
}
