using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Models;

namespace E.ABP.Framework.WebSocket.Services;

using NetWebSocket = global::System.Net.WebSockets.WebSocket;

public class WebSocketEndpointHandler
{
    private readonly ILogger<WebSocketEndpointHandler> _logger;
    private readonly IWebSocketTicketService _ticketService;
    private readonly IWebSocketConnectionService _connectionService;

    public WebSocketEndpointHandler(
        ILogger<WebSocketEndpointHandler> logger,
        IWebSocketTicketService ticketService,
        IWebSocketConnectionService connectionService)
    {
        _logger = logger;
        _ticketService = ticketService;
        _connectionService = connectionService;
    }

    public async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("WebSocket request required.");
            return;
        }

        var ticket = context.Request.Query["ticket"].ToString();
        var ticketInfo = await _ticketService.ConsumeAsync(ticket, context.RequestAborted);
        if (ticketInfo is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid websocket ticket.");
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var connectionId = Guid.NewGuid().ToString("N");
        var onlineUser = BuildOnlineUser(connectionId, ticketInfo, context);

        await _connectionService.RegisterAsync(connectionId, socket, onlineUser, context.RequestAborted);

        try
        {
            await _connectionService.SendToConnectionAsync(
                connectionId,
                "connected",
                new
                {
                    connectionId,
                    userId = onlineUser.UserId,
                    username = onlineUser.Username
                },
                context.RequestAborted);

            await ReceiveLoopAsync(connectionId, socket, context.RequestAborted);
        }
        catch (OperationCanceledException)
        {
            // ignore request aborted
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "WebSocket receive loop failed: {ConnectionId}", connectionId);
        }
        finally
        {
            await _connectionService.UnregisterAsync(connectionId, CancellationToken.None);
            await CloseSocketIfNeededAsync(socket);
        }
    }

    private async Task ReceiveLoopAsync(string connectionId, NetWebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[4 * 1024];
        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            var result = await ReceiveFullMessageAsync(socket, buffer, cancellationToken);
            if (result.CloseStatus.HasValue || result.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            if (result.MessageType != WebSocketMessageType.Text || string.IsNullOrWhiteSpace(result.Text))
            {
                continue;
            }

            if (IsPingMessage(result.Text))
            {
                await _connectionService.SendToConnectionAsync(connectionId, "pong", "pong", cancellationToken);
            }
        }
    }

    private static OnlineUserModel BuildOnlineUser(
        string connectionId,
        WebSocketTicketCacheItem ticketInfo,
        HttpContext context)
    {
        return new OnlineUserModel(connectionId)
        {
            UserId = ticketInfo.UserId,
            TenantId = ticketInfo.TenantId,
            Roles = ticketInfo.Roles,
            Username = ticketInfo.Username,
            LoginTime = DateTime.Now,
            Ipaddr = string.IsNullOrWhiteSpace(ticketInfo.Ipaddr)
                ? context.Connection.RemoteIpAddress?.MapToIPv4().ToString()
                : ticketInfo.Ipaddr,
            LoginLocation = ticketInfo.LoginLocation,
            Browser = ticketInfo.Browser,
            Os = ticketInfo.Os
        };
    }

    private static bool IsPingMessage(string text)
    {
        var trimmed = text.Trim();
        if (string.Equals(trimmed, "ping", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        try
        {
            using var json = JsonDocument.Parse(trimmed);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("event", out var eventNode))
            {
                return string.Equals(eventNode.GetString(), "ping", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            // ignore invalid json
        }

        return false;
    }

    private static async Task<ReceiveMessageResult> ReceiveFullMessageAsync(
        NetWebSocket socket,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
            if (result.Count > 0)
            {
                memoryStream.Write(buffer, 0, result.Count);
            }

            if (result.EndOfMessage)
            {
                var text = result.MessageType == WebSocketMessageType.Text
                    ? Encoding.UTF8.GetString(memoryStream.ToArray())
                    : string.Empty;
                return new ReceiveMessageResult(result.MessageType, result.CloseStatus, text);
            }
        }
    }

    private static async Task CloseSocketIfNeededAsync(NetWebSocket socket)
    {
        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closed", CancellationToken.None);
            }
        }
        catch (ObjectDisposedException)
        {
            // already disposed
        }
    }

    private sealed record ReceiveMessageResult(
        WebSocketMessageType MessageType,
        WebSocketCloseStatus? CloseStatus,
        string Text);
}
