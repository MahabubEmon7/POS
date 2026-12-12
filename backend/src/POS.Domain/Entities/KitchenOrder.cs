using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

public class KitchenOrder : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public string TableNumber { get; set; } = "Takeaway";
    public KitchenOrderStatus Status { get; set; } = KitchenOrderStatus.Pending;
    public string? Notes { get; set; }
    public string ItemsJson { get; set; } = "[]";
    public string CreatedByName { get; set; } = string.Empty;
}
