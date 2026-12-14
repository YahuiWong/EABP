using System.Diagnostics;
using E.ABP.Modules.AuditLogging.Application.Contracts.Dtos;
using E.ABP.Modules.AuditLogging.Application.Services;
using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;
using Shouldly;

namespace E.ABP.Modules.AuditLogging.Application.Test;

public class AuditLoggingServiceTests
{
    private static AuditLoggingService CreateService()
    {
        return new AuditLoggingService(new InMemoryAuditEventStore());
    }

    [Fact]
    public async Task GetListAsync_Should_Filter_By_EventType()
    {
        var service = CreateService();
        await service.RecordAsync(new CreateAuditEventInput { EventType = AuditEventType.Operation, Action = "op-1", UserName = "admin" });
        await service.RecordAsync(new CreateAuditEventInput { EventType = AuditEventType.Login, Action = "login", UserName = "admin" });

        var result = await service.GetListAsync(new AuditQueryInput { EventType = AuditEventType.Operation, MaxResultCount = 20 });

        result.TotalCount.ShouldBe(1);
        result.Items[0].EventType.ShouldBe(AuditEventType.Operation);
    }

    [Fact]
    public async Task GetListAsync_Should_Filter_By_TimeRange()
    {
        var service = CreateService();
        var oldTime = DateTime.UtcNow.AddDays(-3);
        var nowTime = DateTime.UtcNow;

        await service.RecordAsync(new CreateAuditEventInput { EventType = AuditEventType.Operation, Action = "old", CreationTime = oldTime });
        await service.RecordAsync(new CreateAuditEventInput { EventType = AuditEventType.Operation, Action = "new", CreationTime = nowTime });

        var result = await service.GetListAsync(new AuditQueryInput
        {
            EventType = AuditEventType.Operation,
            StartTime = DateTime.UtcNow.AddDays(-1),
            EndTime = DateTime.UtcNow.AddDays(1),
            MaxResultCount = 20
        });

        result.TotalCount.ShouldBe(1);
        result.Items[0].Action.ShouldBe("new");
    }

    [Fact]
    public async Task GetListAsync_Should_Support_Paging()
    {
        var service = CreateService();
        for (var i = 0; i < 30; i++)
        {
            await service.RecordAsync(new CreateAuditEventInput
            {
                EventType = AuditEventType.Business,
                Action = $"event-{i}",
                CreationTime = DateTime.UtcNow.AddSeconds(i)
            });
        }

        var result = await service.GetListAsync(new AuditQueryInput
        {
            EventType = AuditEventType.Business,
            SkipCount = 10,
            MaxResultCount = 5
        });

        result.TotalCount.ShouldBe(30);
        result.Items.Count.ShouldBe(5);
    }

    [Fact]
    public async Task GetListAsync_Performance_Baseline_Should_Be_Reasonable()
    {
        var service = CreateService();
        for (var i = 0; i < 5000; i++)
        {
            await service.RecordAsync(new CreateAuditEventInput
            {
                EventType = AuditEventType.Operation,
                Action = "batch",
                UserName = "perf-user",
                CreationTime = DateTime.UtcNow.AddMilliseconds(i)
            });
        }

        var sw = Stopwatch.StartNew();
        var result = await service.GetListAsync(new AuditQueryInput
        {
            EventType = AuditEventType.Operation,
            UserName = "perf-user",
            MaxResultCount = 100
        });
        sw.Stop();

        result.TotalCount.ShouldBe(5000);
        sw.ElapsedMilliseconds.ShouldBeLessThan(1500);
    }
}
