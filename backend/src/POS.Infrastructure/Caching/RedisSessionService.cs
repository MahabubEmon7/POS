using POS.Application.Common.Interfaces;
using StackExchange.Redis;

namespace POS.Infrastructure.Caching;

/// <summary>
/// Stores and validates refresh tokens in Redis with automatic TTL expiration.
/// </summary>
public class RedisSessionService : IRedisSessionService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisSessionService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    private IDatabase Db => _redis.GetDatabase();

    private static string TokenKey(string token) => $"pos:auth:refresh:{token}";
    private static string UserTokensKey(Guid userId) => $"pos:auth:user:{userId}:tokens";

    public async Task StoreRefreshTokenAsync(Guid userId, string refreshToken, TimeSpan ttl)
    {
        if (!_redis.IsConnected)
        {
            return;
        }

        var tokenKey = TokenKey(refreshToken);
        var userSetKey = UserTokensKey(userId);

        await Db.StringSetAsync(tokenKey, userId.ToString(), ttl);
        await Db.SetAddAsync(userSetKey, refreshToken);
        await Db.KeyExpireAsync(userSetKey, ttl);
    }

    public async Task<Guid?> ValidateRefreshTokenAsync(string refreshToken)
    {
        if (!_redis.IsConnected || string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var value = await Db.StringGetAsync(TokenKey(refreshToken));
        if (value.IsNullOrEmpty || !Guid.TryParse(value.ToString(), out var userId))
        {
            return null;
        }

        return userId;
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken)
    {
        if (!_redis.IsConnected || string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var key = TokenKey(refreshToken);
        var value = await Db.StringGetAsync(key);
        await Db.KeyDeleteAsync(key);

        if (!value.IsNullOrEmpty && Guid.TryParse(value.ToString(), out var userId))
        {
            await Db.SetRemoveAsync(UserTokensKey(userId), refreshToken);
        }
    }

    public async Task RevokeAllUserSessionsAsync(Guid userId)
    {
        if (!_redis.IsConnected)
        {
            return;
        }

        var userSetKey = UserTokensKey(userId);
        var tokens = await Db.SetMembersAsync(userSetKey);

        foreach (var token in tokens)
        {
            if (!token.IsNullOrEmpty)
            {
                await Db.KeyDeleteAsync(TokenKey(token.ToString()));
            }
        }

        await Db.KeyDeleteAsync(userSetKey);
    }
}
