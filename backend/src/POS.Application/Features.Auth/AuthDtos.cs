namespace POS.Application.Features.Auth;

public record LoginRequest(string Identifier, string Password);

public record PinLoginRequest(string Identifier, string Pin);

public record RefreshTokenRequest(string RefreshToken);

public record LogoutRequest(string? RefreshToken);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);

public record UserProfileDto(
    Guid Id,
    string FullName,
    string Username,
    string Email,
    string Role,
    Guid BranchId,
    string BranchName);
