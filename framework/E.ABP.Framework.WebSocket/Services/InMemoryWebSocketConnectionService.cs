using System.Collections.Concurrent;
using E.ABP.Framework.WebSocket.Models;

namespace E.ABP.Framework.WebSocket.Services;

using NetWebSocket = global::System.Net.WebSockets.WebSocket;

public class InMemoryWebSocketConnectionService : IWebSocketConnectionService
{
    private readonly ConcurrentDictionary<string, OnlineUserModel> _onlineUsers = new();
    private readonly ConcurrentQueue<NoticeBroadcastLog> _noticeBroadcastLogs = new();

    public int BroadcastDelayMilliseconds { get; set; }

    public IReadOnlyCollection<NoticeBroadcastLog> NoticeBroadcastLogs => _noticeBroadcastLogs.ToArray();

    public Task RegisterAsync(
        string connectionId,
        NetWebSocket socket,
        OnlineUserModel user,
        CancellationToken cancellationToken = default)
    {
        _onlineUsers.AddOrUpdate(connectionId, user, (_, _) => user);
        return Task.CompletedTask;
    }

    public Task UnregisterAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        _onlineUsers.TryRemove(connectionId, out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OnlineUserModel>> GetOnlineUsersAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OnlineUserModel> users = _onlineUsers.Values.ToList();
        return Task.FromResult(users);
    }

    public Task<bool> HasConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_onlineUsers.ContainsKey(connectionId));
    }

    public Task BroadcastOnlineCountAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task BroadcastNoticeAsync(string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(noticeType, title, content, null, "All", cancellationToken);
    }

    public Task BroadcastNoticeToTenantAsync(Guid tenantId, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(noticeType, title, content, tenantId, "Tenant", cancellationToken);
    }

    public Task SendNoticeToUsersAsync(IEnumerable<Guid> userIds, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(noticeType, title, content, null, "Users", cancellationToken);
    }

    public Task SendToUsersAsync(
        IEnumerable<Guid> userIds,
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task SendNoticeToRolesAsync(IEnumerable<string> roleNames, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        return EnqueueAsync(noticeType, title, content, null, "Roles", cancellationToken);
    }

    private async Task EnqueueAsync(
        string noticeType,
        string title,
        string content,
        Guid? tenantId,
        string targetKind,
        CancellationToken cancellationToken)
    {
        if (BroadcastDelayMilliseconds > 0)
        {
            await Task.Delay(BroadcastDelayMilliseconds, cancellationToken);
        }

        _noticeBroadcastLogs.Enqueue(new NoticeBroadcastLog(
            noticeType,
            title,
            content,
            DateTimeOffset.UtcNow,
            tenantId,
            targetKind));
    }

    public Task SendToConnectionAsync(string connectionId, string eventName, object payload, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public async Task<bool> ForceOutAsync(string connectionId, string message, CancellationToken cancellationToken = default)
    {
        var exists = await HasConnectionAsync(connectionId, cancellationToken);
        await UnregisterAsync(connectionId, cancellationToken);
        return exists;
    }
}

public record NoticeBroadcastLog(
    string NoticeType,
    string Title,
    string Content,
    DateTimeOffset BroadcastAt,
    Guid? TenantId = null,
    string TargetKind = "All");
