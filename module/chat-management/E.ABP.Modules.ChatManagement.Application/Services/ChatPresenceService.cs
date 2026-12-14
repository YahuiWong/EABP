using System.Text.Json;
using FreeRedis;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.ChatManagement.Application.Services;

public class ChatPresenceService : IChatPresenceService, ITransientDependency
{
    private readonly IRedisClient _redisClient;
    private const string OnlineKey = "EABP:Chat:Online";
    private const int PresenceTtlSeconds = 60;

    public ChatPresenceService(IRedisClient redisClient)
    {
        _redisClient = redisClient;
    }

    public async Task RegisterAsync(Guid userId, string connectionId)
    {
        var value = JsonSerializer.Serialize(new { ConnectionId = connectionId, LoginTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds() });
        await _redisClient.HSetAsync<string>(OnlineKey, new Dictionary<string, string> { [userId.ToString()] = value });
        await _redisClient.ExpireAsync(OnlineKey, PresenceTtlSeconds);
    }

    public async Task UnregisterAsync(Guid userId)
    {
        await _redisClient.HDelAsync(OnlineKey, userId.ToString());
    }

    public async Task<HashSet<Guid>> GetOnlineUserIdsAsync()
    {
        var entries = await _redisClient.HGetAllAsync(OnlineKey);
        var userIds = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (Guid.TryParse(entry.Key, out var uid))
            {
                userIds.Add(uid);
            }
        }

        // Re-set TTL to keep the hash alive via sliding expiration
        await _redisClient.ExpireAsync(OnlineKey, PresenceTtlSeconds);
        return userIds;
    }
}
