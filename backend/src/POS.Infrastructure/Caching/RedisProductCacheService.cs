using System.Text.Json;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Catalog;
using StackExchange.Redis;

namespace POS.Infrastructure.Caching;

/// <summary>
/// Caches product DTOs by barcode in Redis for sub-millisecond POS scan lookups.
/// </summary>
public class RedisProductCacheService : IProductCacheService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
    private readonly IConnectionMultiplexer _redis;

    public RedisProductCacheService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    private IDatabase Db => _redis.GetDatabase();
    private static string Key(string barcode) => $"pos:catalog:barcode:{barcode.Trim()}";

    public async Task<ProductDto?> GetByBarcodeAsync(string barcode)
    {
        if (!_redis.IsConnected || string.IsNullOrWhiteSpace(barcode))
        {
            return null;
        }

        var raw = await Db.StringGetAsync(Key(barcode));
        if (raw.IsNullOrEmpty)
        {
            return null;
        }

        return JsonSerializer.Deserialize<ProductDto>(raw.ToString());
    }

    public async Task SetByBarcodeAsync(string barcode, ProductDto product)
    {
        if (!_redis.IsConnected || string.IsNullOrWhiteSpace(barcode))
        {
            return;
        }

        var json = JsonSerializer.Serialize(product);
        await Db.StringSetAsync(Key(barcode), json, CacheTtl);
    }

    public async Task InvalidateBarcodesAsync(IEnumerable<string> barcodes)
    {
        if (!_redis.IsConnected)
        {
            return;
        }

        foreach (var barcode in barcodes.Where(b => !string.IsNullOrWhiteSpace(b)).Distinct())
        {
            await Db.KeyDeleteAsync(Key(barcode));
        }
    }
}
