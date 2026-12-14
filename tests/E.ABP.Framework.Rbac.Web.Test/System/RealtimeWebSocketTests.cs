using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp.Modularity;
using E.ABP.Framework.Rbac.Domain;
using E.ABP.Framework.WebSocket;
using E.ABP.Framework.WebSocket.Caches;
using E.ABP.Framework.WebSocket.Models;
using E.ABP.Framework.WebSocket.Options;
using E.ABP.Framework.WebSocket.Services;
using Xunit;
using NetWebSocket = System.Net.WebSockets.WebSocket;

namespace E.ABP.Framework.Rbac.Test.System;

public class RealtimeWebSocketTests : EABPrameworkRbacTestWebBase
{
    private readonly IWebSocketTicketService _ticketService;

    public RealtimeWebSocketTests()
    {
        _ticketService = GetRequiredService<IWebSocketTicketService>();
    }

    [Fact]
    public async Task WebSocketTicket_Should_Be_One_Time_Consumable()
    {
        var issue = await _ticketService.IssueAsync(new WebSocketTicketCacheItem
        {
            UserId = Guid.NewGuid(),
            Username = "ws-test-user",
            Ipaddr = "127.0.0.1",
            CreationTime = DateTime.UtcNow
        });

        issue.Ticket.ShouldNotBeNullOrWhiteSpace();
        issue.ExpiresInSeconds.ShouldBeGreaterThan(0);

        var firstConsume = await _ticketService.ConsumeAsync(issue.Ticket);
        firstConsume.ShouldNotBeNull();
        firstConsume!.Username.ShouldBe("ws-test-user");

        var secondConsume = await _ticketService.ConsumeAsync(issue.Ticket);
        secondConsume.ShouldBeNull();
    }

    [Fact]
    public async Task ConnectionService_Should_Register_Broadcast_And_ForceOut()
    {
        var connectionService = new WebSocketConnectionService(
            NullLogger<WebSocketConnectionService>.Instance,
            Options.Create(new WebSocketOptions()));
        var socketA = new FakeWebSocket();
        var socketB = new FakeWebSocket();

        await connectionService.RegisterAsync("conn-a", socketA, new OnlineUserModel("conn-a")
        {
            UserId = Guid.NewGuid(),
            Username = "alpha",
            LoginTime = DateTime.Now
        });
        await connectionService.RegisterAsync("conn-b", socketB, new OnlineUserModel("conn-b")
        {
            UserId = Guid.NewGuid(),
            Username = "beta",
            LoginTime = DateTime.Now
        });

        var users = await connectionService.GetOnlineUsersAsync();
        users.Count.ShouldBe(2);

        await connectionService.BroadcastNoticeAsync("Info", "hello", "world");
        socketA.SentMessages.Any(x => x.Contains("\"event\":\"ReceiveNotice\"")).ShouldBeTrue();
        socketB.SentMessages.Any(x => x.Contains("\"event\":\"ReceiveNotice\"")).ShouldBeTrue();

        var forceOutResult = await connectionService.ForceOutAsync("conn-a", "bye");
        forceOutResult.ShouldBeTrue();
        (await connectionService.HasConnectionAsync("conn-a")).ShouldBeFalse();
        socketA.SentMessages.Any(x => x.Contains("\"event\":\"forceOut\"")).ShouldBeTrue();

        await connectionService.UnregisterAsync("conn-b");
        (await connectionService.GetOnlineUsersAsync()).Count.ShouldBe(0);
    }

    [Fact]
    public void DomainModule_Should_Not_Depend_On_SignalR_Module()
    {
        var dependsOnAttribute = typeof(EABPFrameworkRbacDomainModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.Contains("Volo.Abp.AspNetCore.SignalR.AbpAspNetCoreSignalRModule").ShouldBeFalse();
    }

    private sealed class FakeWebSocket : NetWebSocket
    {
        private WebSocketState _state = WebSocketState.Open;
        private readonly ConcurrentQueue<string> _messages = new();
        private WebSocketCloseStatus? _closeStatus;
        private string? _closeStatusDescription;

        public IReadOnlyCollection<string> SentMessages => _messages.ToArray();

        public override WebSocketCloseStatus? CloseStatus => _closeStatus;

        public override string? CloseStatusDescription => _closeStatusDescription;

        public override WebSocketState State => _state;

        public override string SubProtocol => string.Empty;

        public override void Abort()
        {
            _state = WebSocketState.Aborted;
        }

        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
            CancellationToken cancellationToken)
        {
            _closeStatus = closeStatus;
            _closeStatusDescription = statusDescription;
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }

        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
            CancellationToken cancellationToken)
        {
            _closeStatus = closeStatus;
            _closeStatusDescription = statusDescription;
            _state = WebSocketState.CloseSent;
            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            _state = WebSocketState.Closed;
        }

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public override ValueTask<ValueWebSocketReceiveResult> ReceiveAsync(Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage,
            CancellationToken cancellationToken)
        {
            _messages.Enqueue(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count));
            return Task.CompletedTask;
        }

        public override ValueTask SendAsync(ReadOnlyMemory<byte> buffer, WebSocketMessageType messageType,
            bool endOfMessage, CancellationToken cancellationToken = default)
        {
            _messages.Enqueue(Encoding.UTF8.GetString(buffer.Span));
            return ValueTask.CompletedTask;
        }
    }
}
