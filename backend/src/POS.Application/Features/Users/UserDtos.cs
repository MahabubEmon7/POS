namespace POS.Application.Features.Users;

public record RoleLookupDto(Guid Id, string Name, string? Description);

public record BranchLookupDto(Guid Id, string Name, string Code);

public record UserLookupsDto(
    IReadOnlyList<RoleLookupDto> Roles,
    IReadOnlyList<BranchLookupDto> Branches);

public record UserDto(
    Guid Id,
    string FullName,
    string Username,
    string Email,
    Guid RoleId,
    string RoleName,
    Guid BranchId,
    string BranchName,
    bool IsActive,
    DateTime CreatedAtUtc);

public record CreateUserRequest(
    string FullName,
    string Username,
    string Email,
    string Password,
    string? Pin,
    Guid RoleId,
    Guid BranchId,
    bool IsActive = true);

public record UpdateUserRequest(
    string FullName,
    string Email,
    Guid RoleId,
    Guid BranchId,
    bool IsActive,
    string? NewPassword = null,
    string? NewPin = null);
