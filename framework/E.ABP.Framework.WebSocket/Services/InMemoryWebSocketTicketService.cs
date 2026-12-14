using System.Collections.Concurrent;
using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Dtos;

namespace E.ABP.Framework.WebSocket.Services;

public class InMemoryWebSocketTicketService : IWebSocketTicketService
{
    private readonly ConcurrentDictionary<string, WebSocketTicketCacheItem> _tickets = new();

    public Task<WebSocketTicketIssueResultDto> IssueAsync(
        WebSocketTicketCacheItem ticketInfo,
        CancellationToken cancellationToken = default)
    {
        const int expiresInSeconds = 120;
        var ticket = Guid.NewGuid().ToString("N");
        _tickets[ticket] = ticketInfo;

        return Task.FromResult(new WebSocketTicketIssueResultDto
        {
            Ticket = ticket,
            ExpiresInSeconds = expiresInSeconds,
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresInSeconds)
        });
    }

    public Task<WebSocketTicketCacheItem?> ConsumeAsync(string ticket, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ticket))
        {
            return Task.FromResult<WebSocketTicketCacheItem?>(null);
        }

        _tickets.TryRemove(ticket.Trim(), out var value);
        return Task.FromResult(value);
    }
}
