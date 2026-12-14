using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using E.ABP.Framework.WebSocket.Models;
using E.ABP.Framework.WebSocket.Options;

namespace E.ABP.Framework.WebSocket.Services;

using NetWebSocket = global::System.Net.WebSockets.WebSocket;
using WebSocketState = global::System.Net.WebSockets.WebSocketState;
using WebSocketMessageType = global::System.Net.WebSockets.WebSocketMessageType;
using WebSocketCloseStatus = global::System.Net.WebSockets.WebSocketCloseStatus;

public class WebSocketConnectionService : IWebSocketConnectionService
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ConcurrentDictionary<string, ConnectionContext> _connections = new();
    private readonly ILogger<WebSocketConnectionService> _logger;
    private readonly WebSocketOptions _options;

    public WebSocketConnectionService(
        ILogger<WebSocketConnectionService> logger,
        IOptions<WebSocketOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task RegisterAsync(
        string connectionId,
        NetWebSocket socket,
        OnlineUserModel user,
        CancellationToken cancellationToken = default)
    {
        var context = new ConnectionContext(connectionId, socket, user);

        if (user.UserId.HasValue && user.UserId != Guid.Empty)
        {
            var duplicateConnections = _connections.Values
                .Where(x => x.User.UserId == user.UserId && x.ConnectionId != connectionId)
                .ToList();

            foreach (var duplicate in duplicateConnections)
            {
                await ForceOutAsync(duplicate.ConnectionId, _options.ForceOutMessage, cancellationToken);
            }
        }

        _connections.AddOrUpdate(connectionId, context, (_, _) => context);
        _logger.LogDebug("WebSocket connected: {ConnectionId}, online: {OnlineCount}", connectionId, _connections.Count);
        await BroadcastOnlineCountAsync(cancellationToken);
    }

    public async Task UnregisterAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        if (_connections.TryRemove(connectionId, out var context))
        {
            context.Dispose();
            _logger.LogDebug("WebSocket disconnected: {ConnectionId}, online: {OnlineCount}", connectionId, _connections.Count);
            await BroadcastOnlineCountAsync(cancellationToken);
        }
    }

    public Task<IReadOnlyList<OnlineUserModel>> GetOnlineUsersAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OnlineUserModel> users = _connections.Values
            .Select(x => x.User)
            .ToList();
        return Task.FromResult(users);
    }

    public Task<bool> HasConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_connections.ContainsKey(connectionId));
    }

    public Task BroadcastOnlineCountAsync(CancellationToken cancellationToken = default)
    {
        return BroadcastAsync("onlineNum", _connections.Count, _connections.Values, cancellationToken);
    }

    public Task BroadcastNoticeAsync(
        string noticeType,
        string title,
        string content,
        CancellationToken cancellationToken = default)
    {
        return BroadcastAsync(
            "ReceiveNotice",
            new { type = noticeType, title, content },
            _connections.Values,
            cancellationToken);
    }

    public Task BroadcastNoticeToTenantAsync(Guid tenantId, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        var targets = _connections.Values.Where(x => x.User.TenantId == tenantId).ToList();
        return BroadcastAsync(
            "ReceiveNotice",
            new { type = noticeType, title, content },
            targets,
            cancellationToken);
    }

    public Task SendNoticeToUsersAsync(IEnumerable<Guid> userIds, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        var userIdSet = userIds.Distinct().ToHashSet();
        var targets = _connections.Values.Where(x => x.User.UserId.HasValue && userIdSet.Contains(x.User.UserId.Value)).ToList();
        return BroadcastAsync(
            "ReceiveNotice",
            new { type = noticeType, title, content },
            targets,
            cancellationToken);
    }

    public Task SendToUsersAsync(
        IEnumerable<Guid> userIds,
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        var userIdSet = userIds.Distinct().ToHashSet();
        var targets = _connections.Values
            .Where(x => x.User.UserId.HasValue && userIdSet.Contains(x.User.UserId.Value))
            .ToList();
        return BroadcastAsync(eventName, payload, targets, cancellationToken);
    }

    public Task SendNoticeToRolesAsync(IEnumerable<string> roleNames, string noticeType, string title, string content, CancellationToken cancellationToken = default)
    {
        var roleSet = roleNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targets = _connections.Values
            .Where(x => x.User.Roles.Any(role => roleSet.Contains(role)))
            .ToList();
        return BroadcastAsync(
            "ReceiveNotice",
            new { type = noticeType, title, content },
            targets,
            cancellationToken);
    }

    public async Task SendToConnectionAsync(
        string connectionId,
        string eventName,
        object payload,
        CancellationToken cancellationToken = default)
    {
        if (!_connections.TryGetValue(connectionId, out var context))
        {
            return;
        }

        if (!await SendEventAsync(context, eventName, payload, cancellationToken))
        {
            await RemoveAndCloseAsync(context, cancellationToken);
        }
    }

    public async Task<bool> ForceOutAsync(
        string connectionId,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (!_connections.TryGetValue(connectionId, out var context))
        {
            return false;
        }

        await SendEventAsync(context, "forceOut", message, cancellationToken);
        await RemoveAndCloseAsync(context, cancellationToken, WebSocketCloseStatus.PolicyViolation, "force-out");
        await BroadcastOnlineCountAsync(cancellationToken);
        return true;
    }

    private async Task BroadcastAsync(string eventName, object payload, IEnumerable<ConnectionContext> targets, CancellationToken cancellationToken)
    {
        var staleConnections = new List<ConnectionContext>();
        foreach (var connection in targets)
        {
            if (!await SendEventAsync(connection, eventName, payload, cancellationToken))
            {
                staleConnections.Add(connection);
            }
        }

        foreach (var stale in staleConnections)
        {
            await RemoveAndCloseAsync(stale, cancellationToken);
        }
    }

    private async Task<bool> SendEventAsync(
        ConnectionContext connection,
        string eventName,
        object payload,
        CancellationToken cancellationToken)
    {
        if (connection.Socket.State != WebSocketState.Open)
        {
            return false;
        }

        var envelope = new WebSocketEnvelope
        {
            Event = eventName,
            Payload = payload,
            Timestamp = DateTimeOffset.UtcNow
        };
        var message = JsonSerializer.Serialize(envelope, JsonSerializerOptions);
        var bytes = Encoding.UTF8.GetBytes(message);

        var lockAcquired = false;
        try
        {
            await connection.SendLock.WaitAsync(cancellationToken);
            lockAcquired = true;

            if (connection.Socket.State != WebSocketState.Open)
            {
                return false;
            }

            await connection.Socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                endOfMessage: true,
                cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "WebSocket send failed: {ConnectionId}", connection.ConnectionId);
            return false;
        }
        finally
        {
            if (lockAcquired)
            {
                try
                {
                    connection.SendLock.Release();
                }
                catch (ObjectDisposedException)
                {
                    // Connection was concurrently disposed while unwinding; treat as stale.
                }
            }
        }
    }

    private async Task RemoveAndCloseAsync(
        ConnectionContext context,
        CancellationToken cancellationToken,
        WebSocketCloseStatus closeStatus = WebSocketCloseStatus.NormalClosure,
        string closeReason = "closed")
    {
        _connections.TryRemove(context.ConnectionId, out _);
        try
        {
            if (context.Socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await context.Socket.CloseAsync(closeStatus, closeReason, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "WebSocket close failed: {ConnectionId}", context.ConnectionId);
        }
        finally
        {
            context.Dispose();
        }
    }

    private sealed class ConnectionContext : IDisposable
    {
        public ConnectionContext(string connectionId, NetWebSocket socket, OnlineUserModel user)
        {
            ConnectionId = connectionId;
            Socket = socket;
            User = user;
            SendLock = new SemaphoreSlim(1, 1);
        }

        public string ConnectionId { get; }

        public NetWebSocket Socket { get; }

        public OnlineUserModel User { get; }

        public SemaphoreSlim SendLock { get; }

        public void Dispose()
        {
            SendLock.Dispose();
            Socket.Dispose();
        }
    }

    private sealed class WebSocketEnvelope
    {
        public string Event { get; set; } = string.Empty;

        public object Payload { get; set; } = new();

        public DateTimeOffset Timestamp { get; set; }
    }
}
