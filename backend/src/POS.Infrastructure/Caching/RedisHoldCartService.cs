using System.Collections.Concurrent;
using System.Text.Json;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Pos;
using StackExchange.Redis;

namespace POS.Infrastructure.Caching;

/// <summary>
/// Stores held/parked POS carts in Redis (24h TTL) with an in-memory fallback if Redis is offline.
/// </summary>
public class RedisHoldCartService : IHoldCartService
{
    private static readonly TimeSpan HoldTtl = TimeSpan.FromHours(24);
    private static readonly ConcurrentDictionary<string, HoldCartDto> FallbackStore = new();
    private readonly IConnectionMultiplexer _redis;

    public RedisHoldCartService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    private IDatabase Db => _redis.GetDatabase();
    private static string CartKey(Guid branchId, string holdId) => $"pos:hold:{branchId}:{holdId}";
    private static string IndexKey(Guid branchId) => $"pos:hold:{branchId}:ids";

    public async Task<HoldCartDto> SaveAsync(Guid branchId, string cashierName, HoldCartRequest request)
    {
        var holdId = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var dto = new HoldCartDto(
            holdId,
            string.IsNullOrWhiteSpace(request.Label) ? $"Hold #{holdId}" : request.Label.Trim(),
            cashierName,
            request.CustomerName?.Trim(),
            request.DiscountAmount,
            DateTime.UtcNow,
            request.Items);

        if (!_redis.IsConnected)
        {
            FallbackStore[CartKey(branchId, holdId)] = dto;
            return dto;
        }

        var json = JsonSerializer.Serialize(dto);
        await Db.StringSetAsync(CartKey(branchId, holdId), json, HoldTtl);
        await Db.SetAddAsync(IndexKey(branchId), holdId);
        await Db.KeyExpireAsync(IndexKey(branchId), HoldTtl);
        return dto;
    }

    public async Task<IReadOnlyList<HoldCartDto>> GetAllAsync(Guid branchId)
    {
        if (!_redis.IsConnected)
        {
            var prefix = $"pos:hold:{branchId}:";
            return FallbackStore
                .Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                .Select(kv => kv.Value)
                .OrderByDescending(c => c.HeldAtUtc)
                .ToList();
        }

        var ids = await Db.SetMembersAsync(IndexKey(branchId));
        var result = new List<HoldCartDto>();

        foreach (var idVal in ids)
        {
            var holdId = idVal.ToString();
            var raw = await Db.StringGetAsync(CartKey(branchId, holdId));
            if (raw.IsNullOrEmpty)
            {
                await Db.SetRemoveAsync(IndexKey(branchId), idVal);
                continue;
            }

            var item = JsonSerializer.Deserialize<HoldCartDto>(raw.ToString());
            if (item is not null)
            {
                result.Add(item);
            }
        }

        return result.OrderByDescending(c => c.HeldAtUtc).ToList();
    }

    public async Task DeleteAsync(Guid branchId, string holdId)
    {
        FallbackStore.TryRemove(CartKey(branchId, holdId), out _);

        if (!_redis.IsConnected)
        {
            return;
        }

        await Db.KeyDeleteAsync(CartKey(branchId, holdId));
        await Db.SetRemoveAsync(IndexKey(branchId), holdId);
    }
}
