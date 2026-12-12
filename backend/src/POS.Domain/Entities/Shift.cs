using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

public class Shift : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public Guid CashierUserId { get; set; }
    public User CashierUser { get; set; } = null!;

    public string CounterName { get; set; } = "Counter-1";
    public ShiftStatus Status { get; set; } = ShiftStatus.Open;

    public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }

    public decimal OpeningCash { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal? ClosingCash { get; set; }
    public decimal? CashDifference { get; set; }
    public string? Notes { get; set; }

    public ICollection<SalesInvoice> SalesInvoices { get; set; } = new List<SalesInvoice>();
}
