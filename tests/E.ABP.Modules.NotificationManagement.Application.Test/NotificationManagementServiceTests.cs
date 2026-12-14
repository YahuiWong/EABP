using E.ABP.Framework.WebSocket.Services;
using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos;
using E.ABP.Modules.NotificationManagement.Application.Services;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Notifications;
using Shouldly;

namespace E.ABP.Modules.NotificationManagement.Application.Test;

public class NotificationManagementServiceTests
{
    [Fact]
    public async Task UpsertAsync_Should_Create_Notification()
    {
        var service = CreateService();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "System Upgrade",
            Content = "Platform will be upgraded tonight.",
            Type = "Announcement",
            IsPublished = false
        });

        created.Id.ShouldNotBe(Guid.Empty);
        created.Title.ShouldBe("System Upgrade");
        created.IsPublished.ShouldBeFalse();
        created.TargetScope.ShouldBe(NotificationTargetScope.All);
    }

    [Fact]
    public async Task PublishAsync_Should_Update_Publish_Status()
    {
        var (service, webSocket) = CreateServiceWithSocket();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "Maintenance",
            Content = "Service maintenance window.",
            IsPublished = false
        });

        var published = await service.PublishAsync(created.Id);

        published.IsPublished.ShouldBeTrue();
        published.PublishedTime.ShouldNotBeNull();
        (await service.GetAsync(created.Id))!.IsPublished.ShouldBeTrue();
        webSocket.NoticeBroadcastLogs.Count.ShouldBe(1);
    }

    [Fact]
    public async Task UpsertAsync_Should_Broadcast_With_User_Target_Scope()
    {
        var (service, webSocket) = CreateServiceWithSocket();
        var userId = Guid.NewGuid();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "User scoped",
            Content = "Only selected users should receive this.",
            IsPublished = true,
            TargetScope = NotificationTargetScope.Users,
            TargetUserIds = [userId.ToString()]
        });

        created.TargetScope.ShouldBe(NotificationTargetScope.Users);
        webSocket.NoticeBroadcastLogs.Count.ShouldBe(1);
        webSocket.NoticeBroadcastLogs.Last().TargetKind.ShouldBe("Users");
    }

    [Fact]
    public async Task UpsertAsync_Should_Broadcast_With_Role_Target_Scope()
    {
        var (service, webSocket) = CreateServiceWithSocket();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "Role scoped",
            Content = "Only selected roles should receive this.",
            IsPublished = true,
            TargetScope = NotificationTargetScope.Roles,
            TargetRoleNames = ["admin"]
        });

        created.TargetScope.ShouldBe(NotificationTargetScope.Roles);
        webSocket.NoticeBroadcastLogs.Count.ShouldBe(1);
        webSocket.NoticeBroadcastLogs.Last().TargetKind.ShouldBe("Roles");
    }

    [Fact]
    public async Task UpsertAsync_Should_Broadcast_With_Tenant_Target_Scope()
    {
        var (service, webSocket) = CreateServiceWithSocket();
        var tenantId = Guid.NewGuid();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "Tenant scoped",
            Content = "Only current tenant should receive this.",
            IsPublished = true,
            TargetScope = NotificationTargetScope.Tenant,
            TenantId = tenantId
        });

        created.TargetScope.ShouldBe(NotificationTargetScope.Tenant);
        webSocket.NoticeBroadcastLogs.Count.ShouldBe(1);
        webSocket.NoticeBroadcastLogs.Last().TargetKind.ShouldBe("Tenant");
        webSocket.NoticeBroadcastLogs.Last().TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public async Task GetListAsync_Should_Support_Keyword_Status_And_Scope_Filter()
    {
        var service = CreateService();

        await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "Tenant onboarding",
            Content = "Guide for tenant setup",
            IsPublished = true,
            TargetScope = NotificationTargetScope.Tenant
        });

        await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "Feature preview",
            Content = "Preview the new feature module",
            IsPublished = false,
            TargetScope = NotificationTargetScope.Users,
            TargetUserIds = [Guid.NewGuid().ToString()]
        });

        var published = await service.GetListAsync(new NotificationGetListInput { IsPublished = true });
        var withKeyword = await service.GetListAsync(new NotificationGetListInput { Keyword = "feature" });
        var usersOnly = await service.GetListAsync(new NotificationGetListInput { TargetScope = NotificationTargetScope.Users });

        published.Count.ShouldBe(1);
        withKeyword.Count.ShouldBe(1);
        withKeyword[0].Title.ShouldBe("Feature preview");
        usersOnly.Count.ShouldBe(1);
        usersOnly[0].TargetScope.ShouldBe(NotificationTargetScope.Users);
    }

    [Fact]
    public async Task BatchPublishAsync_Should_Publish_All_Items()
    {
        var service = CreateService();
        var first = await service.UpsertAsync(new UpsertNotificationInput { Title = "N1", Content = "C1" });
        var second = await service.UpsertAsync(new UpsertNotificationInput { Title = "N2", Content = "C2" });

        var result = await service.BatchPublishAsync(new NotificationBatchPublishInput
        {
            Ids = [first.Id, second.Id],
            IsPublished = true
        });

        result.Count.ShouldBe(2);
        result.All(x => x.IsPublished).ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteAsync_Should_Remove_Notification()
    {
        var service = CreateService();

        var created = await service.UpsertAsync(new UpsertNotificationInput
        {
            Title = "To Delete",
            Content = "Delete me"
        });

        await service.DeleteAsync(created.Id);

        (await service.GetAsync(created.Id)).ShouldBeNull();
    }

    private static NotificationManagementService CreateService()
    {
        return CreateServiceWithSocket().service;
    }

    private static (NotificationManagementService service, InMemoryWebSocketConnectionService webSocket) CreateServiceWithSocket()
    {
        var webSocket = new InMemoryWebSocketConnectionService();
        return (new NotificationManagementService(new InMemoryNotificationStore(), webSocket), webSocket);
    }
}
