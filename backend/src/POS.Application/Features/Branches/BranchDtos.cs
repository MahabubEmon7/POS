namespace POS.Application.Features.Branches;

public record BranchDto(
    Guid Id,
    string Name,
    string Code,
    string? Address,
    string? Phone,
    bool IsActive);

public record SaveBranchRequest(
    string Name,
    string Code,
    string? Address,
    string? Phone,
    bool IsActive = true);

public record StockTransferRequest(
    Guid ProductId,
    Guid FromBranchId,
    Guid ToBranchId,
    decimal Quantity,
    string? Notes);
