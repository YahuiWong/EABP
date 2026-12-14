using Shouldly;
using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;
using E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;
using E.ABP.Framework.Rbac.Test;
using E.ABP.Framework.WebSocket;
using E.ABP.Framework.WebSocket.Services;
using Xunit;
using System.Diagnostics;

namespace E.ABP.Framework.Rbac.Test.System;

public class NoticeRealtimePushTests : EABPrameworkRbacTestWebBase
{
    private readonly INoticeService _noticeService;
    private readonly InMemoryWebSocketConnectionService? _webSocketConnectionService;

    public NoticeRealtimePushTests()
    {
        _noticeService = GetRequiredService<INoticeService>();
        _webSocketConnectionService = GetRequiredService<IWebSocketConnectionService>() as InMemoryWebSocketConnectionService;
    }

    [Fact]
    public async Task CreateAsync_Should_Not_Be_Blocked_By_Slow_Broadcast()
    {
        _webSocketConnectionService.ShouldNotBeNull();
        _webSocketConnectionService!.BroadcastDelayMilliseconds = 2000;
        try
        {
            var beforeCount = _webSocketConnectionService.NoticeBroadcastLogs.Count;
            var stopwatch = Stopwatch.StartNew();
            var created = await _noticeService.CreateAsync(new NoticeCreateInput
            {
                Title = $"慢推送不阻塞-{Guid.NewGuid():N}".Substring(0, 16),
                Content = "广播慢时创建不应被阻塞",
                Type = NoticeTypeEnum.Popup,
                OrderNum = 2,
                State = true
            });
            stopwatch.Stop();

            created.ShouldNotBeNull();
            stopwatch.ElapsedMilliseconds.ShouldBeLessThan(1200);

            var afterCount = await WaitForBroadcastCountAsync(beforeCount + 1);
            afterCount.ShouldBe(beforeCount + 1);
        }
        finally
        {
            _webSocketConnectionService.BroadcastDelayMilliseconds = 0;
        }
    }

    [Fact]
    public async Task CreateAsync_Should_Broadcast_Notice_To_WebSocket()
    {
        _webSocketConnectionService.ShouldNotBeNull();
        _webSocketConnectionService!.BroadcastDelayMilliseconds = 0;
        var beforeCount = _webSocketConnectionService!.NoticeBroadcastLogs.Count;

        var created = await _noticeService.CreateAsync(new NoticeCreateInput
        {
            Title = $"自动推送公告-{Guid.NewGuid():N}".Substring(0, 16),
            Content = "公告创建后应自动触发 WS 推送",
            Type = NoticeTypeEnum.Popup,
            OrderNum = 1,
            State = true
        });

        created.ShouldNotBeNull();
        var afterCount = await WaitForBroadcastCountAsync(beforeCount + 1);
        afterCount.ShouldBe(beforeCount + 1);

        var last = _webSocketConnectionService.NoticeBroadcastLogs.Last();
        last.NoticeType.ShouldBe(NoticeTypeEnum.Popup.ToString());
        last.Title.ShouldBe(created.Title);
        last.Content.ShouldBe("公告创建后应自动触发 WS 推送");
    }

    private async Task<int> WaitForBroadcastCountAsync(int expectedCount)
    {
        for (var i = 0; i < 30; i++)
        {
            var current = _webSocketConnectionService!.NoticeBroadcastLogs.Count;
            if (current >= expectedCount)
            {
                return current;
            }

            await Task.Delay(100);
        }

        return _webSocketConnectionService!.NoticeBroadcastLogs.Count;
    }
}
