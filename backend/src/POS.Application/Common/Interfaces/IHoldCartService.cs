using POS.Application.Features.Pos;

namespace POS.Application.Common.Interfaces;

/// <summary>
/// Manages parked/held POS carts in Redis (with TTL).
/// </summary>
public interface IHoldCartService
{
    Task<HoldCartDto> SaveAsync(Guid branchId, string cashierName, HoldCartRequest request);
    Task<IReadOnlyList<HoldCartDto>> GetAllAsync(Guid branchId);
    Task DeleteAsync(Guid branchId, string holdId);
}
