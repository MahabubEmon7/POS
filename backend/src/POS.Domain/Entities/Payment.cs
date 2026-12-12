using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid SalesInvoiceId { get; set; }
    public SalesInvoice SalesInvoice { get; set; } = null!;

    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public string? Reference { get; set; }
}
