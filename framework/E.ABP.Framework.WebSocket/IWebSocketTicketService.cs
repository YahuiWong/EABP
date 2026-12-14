using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Dtos;

namespace E.ABP.Framework.WebSocket;

public interface IWebSocketTicketService
{
    Task<WebSocketTicketIssueResultDto> IssueAsync(WebSocketTicketCacheItem ticketInfo,
        CancellationToken cancellationToken = default);

    Task<WebSocketTicketCacheItem?> ConsumeAsync(string ticket, CancellationToken cancellationToken = default);
}
