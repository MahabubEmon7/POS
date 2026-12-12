using POS.Domain.Common;

namespace POS.Domain.Entities;

public class SalesInvoice : BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid ShiftId { get; set; }
    public Shift Shift { get; set; } = null!;

    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public Guid CashierUserId { get; set; }
    public User CashierUser { get; set; } = null!;

    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }

    public DateTime SoldAtUtc { get; set; } = DateTime.UtcNow;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal DueAmount { get; set; }
    public decimal ChangeAmount { get; set; }
    public string? PromoCode { get; set; }
    public decimal LoyaltyPointsEarned { get; set; }
    public decimal LoyaltyPointsRedeemed { get; set; }
    public string? Notes { get; set; }

    public ICollection<SalesInvoiceItem> Items { get; set; } = new List<SalesInvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
