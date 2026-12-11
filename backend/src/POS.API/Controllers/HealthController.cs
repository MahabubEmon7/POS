using Microsoft.AspNetCore.Mvc;
using POS.Infrastructure.Persistence;
using StackExchange.Redis;

namespace POS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly PosDbContext _dbContext;
    private readonly IConnectionMultiplexer _redis;

    public HealthController(PosDbContext dbContext, IConnectionMultiplexer redis)
    {
        _dbContext = dbContext;
        _redis = redis;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var sqlOk = await _dbContext.Database.CanConnectAsync(cancellationToken);
        var redisOk = _redis.IsConnected;

        return Ok(new
        {
            status = sqlOk && redisOk ? "Healthy" : "Degraded",
            sqlServer = sqlOk ? "Connected" : "Disconnected",
            redis = redisOk ? "Connected" : "Disconnected",
            timestampUtc = DateTime.UtcNow
        });
    }
}
