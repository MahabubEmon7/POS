using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

public class CustomerDuePayment : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Reference { get; set; }
    public string? Notes { get; set; }

    public Guid CollectedByUserId { get; set; }
    public User CollectedByUser { get; set; } = null!;

    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
}
