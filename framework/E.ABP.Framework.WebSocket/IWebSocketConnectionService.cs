using E.ABP.Framework.WebSocket.Models;

namespace E.ABP.Framework.WebSocket;

using NetWebSocket = global::System.Net.WebSockets.WebSocket;

public interface IWebSocketConnectionService
{
    Task RegisterAsync(string connectionId, NetWebSocket socket, OnlineUserModel user,
        CancellationToken cancellationToken = default);

    Task UnregisterAsync(string connectionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OnlineUserModel>> GetOnlineUsersAsync(CancellationToken cancellationToken = default);

    Task<bool> HasConnectionAsync(string connectionId, CancellationToken cancellationToken = default);

    Task BroadcastOnlineCountAsync(CancellationToken cancellationToken = default);

    Task BroadcastNoticeAsync(string noticeType, string title, string content,
        CancellationToken cancellationToken = default);

    Task BroadcastNoticeToTenantAsync(Guid tenantId, string noticeType, string title, string content,
        CancellationToken cancellationToken = default);

    Task SendNoticeToUsersAsync(IEnumerable<Guid> userIds, string noticeType, string title, string content,
        CancellationToken cancellationToken = default);

    Task SendToUsersAsync(IEnumerable<Guid> userIds, string eventName, object payload,
        CancellationToken cancellationToken = default);

    Task SendNoticeToRolesAsync(IEnumerable<string> roleNames, string noticeType, string title, string content,
        CancellationToken cancellationToken = default);

    Task SendToConnectionAsync(string connectionId, string eventName, object payload,
        CancellationToken cancellationToken = default);

    Task<bool> ForceOutAsync(string connectionId, string message, CancellationToken cancellationToken = default);
}
