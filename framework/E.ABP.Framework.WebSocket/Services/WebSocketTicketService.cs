using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Volo.Abp.Caching;
using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Dtos;
using E.ABP.Framework.WebSocket.Options;

namespace E.ABP.Framework.WebSocket.Services;

public class WebSocketTicketService : IWebSocketTicketService
{
    private readonly IDistributedCache<WebSocketTicketCacheItem, WebSocketTicketCacheKey> _ticketCache;
    private readonly WebSocketOptions _options;

    public WebSocketTicketService(
        IDistributedCache<WebSocketTicketCacheItem, WebSocketTicketCacheKey> ticketCache,
        IOptions<WebSocketOptions> options)
    {
        _ticketCache = ticketCache;
        _options = options.Value;
    }

    public async Task<WebSocketTicketIssueResultDto> IssueAsync(
        WebSocketTicketCacheItem ticketInfo,
        CancellationToken cancellationToken = default)
    {
        var expiresInSeconds = Math.Max(30, _options.TicketExpireSeconds);
        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresInSeconds);
        var ticket = Guid.NewGuid().ToString("N");

        await _ticketCache.SetAsync(
            new WebSocketTicketCacheKey(ticket),
            ticketInfo,
            new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromSeconds(expiresInSeconds)
            });

        return new WebSocketTicketIssueResultDto
        {
            Ticket = ticket,
            ExpiresInSeconds = expiresInSeconds,
            ExpiresAt = expiresAt
        };
    }

    public async Task<WebSocketTicketCacheItem?> ConsumeAsync(string ticket, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ticket))
        {
            return null;
        }

        var key = new WebSocketTicketCacheKey(ticket.Trim());
        var value = await _ticketCache.GetAsync(key);
        if (value is not null)
        {
            await _ticketCache.RemoveAsync(key);
        }

        return value;
    }
}
