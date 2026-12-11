using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Represents a store branch / location.
/// </summary>
public class Branch : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<User> Users { get; set; } = new List<User>();
}
