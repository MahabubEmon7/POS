namespace POS.Application.Common.Interfaces;

/// <summary>
/// Manages refresh tokens and active user sessions in Redis.
/// </summary>
public interface IRedisSessionService
{
    Task StoreRefreshTokenAsync(Guid userId, string refreshToken, TimeSpan ttl);
    Task<Guid?> ValidateRefreshTokenAsync(string refreshToken);
    Task RevokeRefreshTokenAsync(string refreshToken);
    Task RevokeAllUserSessionsAsync(Guid userId);
}
