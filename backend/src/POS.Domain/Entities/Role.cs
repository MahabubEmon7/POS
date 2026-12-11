using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Represents an authorization role (e.g., Admin, Manager, Cashier).
/// </summary>
public class Role : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}
