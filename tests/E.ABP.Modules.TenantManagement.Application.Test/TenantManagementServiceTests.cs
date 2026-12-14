using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.EventBus;
using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;
using E.ABP.Modules.TenantManagement.Application.Services;
using E.ABP.Modules.TenantManagement.Domain.Models;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
using TenantConnectionConfigStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantConnectionConfigStore;
using TenantDbMigrationSyncRecordStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantDbMigrationSyncRecordStore;
using TenantProfileStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantStore;
using TenantRuntimeOptionStore = E.ABP.Modules.TenantManagement.Domain.Repositories.ITenantRuntimeOptionStore;

namespace E.ABP.Modules.TenantManagement.Application.Test;

public class TenantManagementServiceTests
{
    [Fact]
    public async Task GetCurrentAsync_Should_Return_Null_When_CurrentTenant_NotAvailable()
    {
        var sut = CreateSut(out var currentTenant, out _, out _, out _, out _, out _);
        currentTenant.IsAvailable.Returns(false);
        currentTenant.Id.Returns((Guid?)null);
        currentTenant.Name.Returns((string?)null);

        var result = await sut.GetCurrentAsync();

        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetCurrentAsync_Should_Return_Store_Data_When_Available()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(out var currentTenant, out var store, out _, out _, out _, out _);
        currentTenant.IsAvailable.Returns(true);
        currentTenant.Id.Returns(tenantId);
        currentTenant.Name.Returns("tenant-a");
        store.FindByIdAsync(tenantId).Returns(new TenantProfile
        {
            Id = tenantId,
            Name = "tenant-store",
            IsActive = true,
            Description = "from store"
        });

        var result = await sut.GetCurrentAsync();

        result.ShouldNotBeNull();
        result.Id.ShouldBe(tenantId);
        result.Name.ShouldBe("tenant-store");
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Name_Exists()
    {
        var sut = CreateSut(out _, out var store, out _, out _, out _, out _);
        store.FindByNameAsync("Tenant-A").Returns(new TenantProfile { Id = Guid.NewGuid(), Name = "Tenant-A" });

        var act = () => sut.CreateAsync(new TenantCreateInputVo
        {
            Name = "Tenant-A",
            IsActive = true
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task UpdateAsync_Should_Throw_When_Id_Not_Found()
    {
        var sut = CreateSut(out _, out var store, out _, out _, out _, out _);
        store.FindByIdAsync(Arg.Any<Guid>()).Returns((TenantProfile?)null);

        var act = () => sut.UpdateAsync(Guid.NewGuid(), new TenantUpdateInputVo
        {
            Name = "Tenant-A",
            IsActive = true
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task GetStatisticsAsync_Should_Use_Store_Counts()
    {
        var sut = CreateSut(out _, out var store, out _, out _, out _, out _);
        store.GetCountAsync(null, null).Returns(10);
        store.GetCountAsync(null, true).Returns(7);

        var result = await sut.GetStatisticsAsync();

        result.TotalCount.ShouldBe(10);
        result.ActiveCount.ShouldBe(7);
    }

    [Fact]
    public async Task GetListAsync_Should_Translate_Page_To_Offset()
    {
        var sut = CreateSut(out _, out var store, out _, out _, out _, out _);
        store.GetCountAsync("tenant", null).Returns(1);
        store.GetListAsync("tenant", null, 10, 10).Returns(new List<TenantProfile>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "tenant-1",
                IsActive = true,
                CreationTime = DateTime.UtcNow
            }
        });

        var result = await sut.GetListAsync(new TenantGetListInputVo
        {
            Name = "tenant",
            SkipCount = 2,
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        await store.Received(1).GetListAsync("tenant", null, 10, 10);
    }

    [Fact]
    public async Task CreateConnectionConfigAsync_Should_Create_And_Publish_Event()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(
            out _,
            out _,
            out var connectionStore,
            out _,
            out var runtimeProvider,
            out var eventPublisher);

        connectionStore.FindByTenantAndNameAsync(tenantId, "Audit", null).Returns((TenantConnectionConfig?)null);
        connectionStore.InsertAsync(Arg.Any<TenantConnectionConfig>())
            .Returns(call => call.Arg<TenantConnectionConfig>());

        var result = await sut.CreateConnectionConfigAsync(new TenantConnectionConfigCreateInputVo
        {
            TenantId = tenantId,
            ConnectionName = "Audit",
            ConnectionString = "Data Source=audit.db",
            DbType = "Sqlite",
            IsEnabled = true
        });

        result.TenantId.ShouldBe(tenantId);
        result.ConnectionName.ShouldBe("Audit");
        await runtimeProvider.Received(1).InvalidateAsync(tenantId, null, Arg.Any<CancellationToken>());
        await eventPublisher.Received(1).PublishAsync(
            Arg.Is<TenantRuntimeConfigChangedEto>(x => x.TenantId == tenantId && x.Reason == "connection-config-created"),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateConnectionConfigAsync_Should_Throw_When_Duplicated_Name()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(out _, out _, out var connectionStore, out _, out _, out _);
        connectionStore.FindByTenantAndNameAsync(tenantId, "Audit", null).Returns(new TenantConnectionConfig
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConnectionName = "Audit"
        });

        var act = () => sut.CreateConnectionConfigAsync(new TenantConnectionConfigCreateInputVo
        {
            TenantId = tenantId,
            ConnectionName = "Audit",
            ConnectionString = "Data Source=audit.db"
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task UpdateConnectionConfigAsync_Should_Throw_When_DbType_Invalid()
    {
        var sut = CreateSut(out _, out _, out _, out _, out _, out _);

        var act = () => sut.UpdateConnectionConfigAsync(Guid.NewGuid(), new TenantConnectionConfigUpdateInputVo
        {
            ConnectionName = "Audit",
            ConnectionString = "Data Source=audit.db",
            DbType = "NotARealDb"
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task CreateRuntimeOptionAsync_Should_Create_And_Publish_Event()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(
            out _,
            out _,
            out _,
            out var runtimeOptionStore,
            out var runtimeProvider,
            out var eventPublisher);

        runtimeOptionStore.FindByTenantAndKeyAsync(tenantId, "Dictionary", "Language")
            .Returns((TenantRuntimeOption?)null);
        runtimeOptionStore.InsertAsync(Arg.Any<TenantRuntimeOption>())
            .Returns(call => call.Arg<TenantRuntimeOption>());

        var result = await sut.CreateRuntimeOptionAsync(new TenantRuntimeOptionCreateInputVo
        {
            TenantId = tenantId,
            OptionGroup = "Dictionary",
            OptionKey = "Language",
            OptionValue = "zh-CN",
            IsEnabled = true
        });

        result.OptionGroup.ShouldBe("Dictionary");
        result.OptionKey.ShouldBe("Language");
        await runtimeProvider.Received(1).InvalidateAsync(tenantId, null, Arg.Any<CancellationToken>());
        await eventPublisher.Received(1).PublishAsync(
            Arg.Is<TenantRuntimeConfigChangedEto>(x => x.TenantId == tenantId && x.Reason == "runtime-option-created"),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateRuntimeOptionAsync_Should_Throw_When_NotFound()
    {
        var sut = CreateSut(out _, out _, out _, out var runtimeOptionStore, out _, out _);
        runtimeOptionStore.FindByIdAsync(Arg.Any<Guid>()).Returns((TenantRuntimeOption?)null);

        var act = () => sut.UpdateRuntimeOptionAsync(Guid.NewGuid(), new TenantRuntimeOptionUpdateInputVo
        {
            OptionGroup = "Dictionary",
            OptionKey = "Language",
            OptionValue = "en-US"
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task DeleteRuntimeOptionAsync_Should_Publish_When_Entity_Exists()
    {
        var tenantId = Guid.NewGuid();
        var optionId = Guid.NewGuid();
        var sut = CreateSut(
            out _,
            out _,
            out _,
            out var runtimeOptionStore,
            out var runtimeProvider,
            out var eventPublisher);

        runtimeOptionStore.FindByIdAsync(optionId).Returns(new TenantRuntimeOption
        {
            Id = optionId,
            TenantId = tenantId,
            OptionGroup = "Dictionary",
            OptionKey = "Language",
            OptionValue = "zh-CN",
            IsEnabled = true
        });

        await sut.DeleteRuntimeOptionAsync(optionId);

        await runtimeOptionStore.Received(1).DeleteAsync(optionId);
        await runtimeProvider.Received(1).InvalidateAsync(tenantId, null, Arg.Any<CancellationToken>());
        await eventPublisher.Received(1).PublishAsync(
            Arg.Is<TenantRuntimeConfigChangedEto>(x => x.TenantId == tenantId && x.Reason == "runtime-option-deleted"),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RequestDbMigrationAsync_Should_Create_SyncRecord_And_Publish_Event()
    {
        var tenantId = Guid.NewGuid();
        var sut = CreateSut(out _, out _, out _, out _, out var syncRecordStore, out _, out var eventPublisher);
        syncRecordStore.InsertAsync(Arg.Any<TenantDbMigrationSyncRecord>())
            .Returns(call => call.Arg<TenantDbMigrationSyncRecord>());

        var result = await sut.RequestDbMigrationAsync(new TenantDbMigrationRequestInputVo
        {
            TenantId = tenantId,
            ServiceName = "cms",
            Mode = "All",
            ModuleNames = ["CmsManagement"],
            TargetVersion = "2026.03.10.1"
        });

        result.TenantId.ShouldBe(tenantId);
        result.ServiceName.ShouldBe("cms");
        result.SyncRecordId.ShouldNotBe(Guid.Empty);
        result.RequestId.ShouldNotBe(Guid.Empty);
        await syncRecordStore.Received(1).InsertAsync(
            Arg.Is<TenantDbMigrationSyncRecord>(x =>
                x.TenantId == tenantId &&
                x.ServiceName == "cms" &&
                x.Status == "Pending"));
        await eventPublisher.Received(1).PublishAsync(
            Arg.Is<TenantDbMigrationRequestedEto>(x =>
                x.TenantId == tenantId &&
                x.ServiceName == "cms" &&
                x.TargetVersion == "2026.03.10.1" &&
                x.ModuleNames.Count == 1 &&
                x.ModuleNames[0] == "CmsManagement"),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RetryDbMigrationAsync_Should_Create_New_Request_For_Failed_Record()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var sourceRequestId = Guid.NewGuid();
        var sut = CreateSut(out _, out _, out _, out _, out var syncRecordStore, out _, out var eventPublisher);

        syncRecordStore.FindByIdAsync(recordId).Returns(new TenantDbMigrationSyncRecord
        {
            Id = recordId,
            RequestId = sourceRequestId,
            TenantId = tenantId,
            ServiceName = "cms",
            Mode = "All",
            ModuleNamesJson = "[\"CmsManagement\"]",
            Status = "Failed",
            RetryCount = 1,
            RequestedAt = DateTime.UtcNow.AddMinutes(-10)
        });
        syncRecordStore.InsertAsync(Arg.Any<TenantDbMigrationSyncRecord>())
            .Returns(call => call.Arg<TenantDbMigrationSyncRecord>());

        var result = await sut.RetryDbMigrationAsync(new TenantDbMigrationRetryInputVo
        {
            SyncRecordId = recordId
        });

        result.TenantId.ShouldBe(tenantId);
        result.ServiceName.ShouldBe("cms");
        result.RetryCount.ShouldBe(2);
        result.RetryOfRequestId.ShouldBe(sourceRequestId);
        result.RequestId.ShouldNotBe(sourceRequestId);
        await syncRecordStore.Received(1).InsertAsync(
            Arg.Is<TenantDbMigrationSyncRecord>(x =>
                x.RetryOfRequestId == sourceRequestId &&
                x.RetryCount == 2 &&
                x.Status == "Pending"));
        await eventPublisher.Received(1).PublishAsync(
            Arg.Is<TenantDbMigrationRequestedEto>(x => x.RequestId == result.RequestId),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RetryDbMigrationAsync_Should_Throw_When_Status_Not_Allowed()
    {
        var recordId = Guid.NewGuid();
        var sut = CreateSut(out _, out _, out _, out _, out var syncRecordStore, out _, out _);
        syncRecordStore.FindByIdAsync(recordId).Returns(new TenantDbMigrationSyncRecord
        {
            Id = recordId,
            RequestId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = "All",
            Status = "Running",
            RequestedAt = DateTime.UtcNow
        });

        var act = () => sut.RetryDbMigrationAsync(new TenantDbMigrationRetryInputVo
        {
            SyncRecordId = recordId
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    private static TenantManagementService CreateSut(
        out ICurrentTenant currentTenant,
        out TenantProfileStore tenantStore,
        out TenantConnectionConfigStore tenantConnectionConfigStore,
        out TenantRuntimeOptionStore tenantRuntimeOptionStore,
        out TenantDbMigrationSyncRecordStore tenantDbMigrationSyncRecordStore,
        out ITenantRuntimeConfigProvider tenantRuntimeConfigProvider,
        out IEabpEventPublisher eventPublisher)
    {
        currentTenant = Substitute.For<ICurrentTenant>();
        tenantStore = Substitute.For<TenantProfileStore>();
        tenantConnectionConfigStore = Substitute.For<TenantConnectionConfigStore>();
        tenantRuntimeOptionStore = Substitute.For<TenantRuntimeOptionStore>();
        tenantDbMigrationSyncRecordStore = Substitute.For<TenantDbMigrationSyncRecordStore>();
        tenantRuntimeConfigProvider = Substitute.For<ITenantRuntimeConfigProvider>();
        eventPublisher = Substitute.For<IEabpEventPublisher>();

        return new TenantManagementService(
            currentTenant,
            tenantStore,
            tenantConnectionConfigStore,
            tenantRuntimeOptionStore,
            tenantDbMigrationSyncRecordStore,
            tenantRuntimeConfigProvider,
            eventPublisher);
    }

    private static TenantManagementService CreateSut(
        out ICurrentTenant currentTenant,
        out TenantProfileStore tenantStore,
        out TenantConnectionConfigStore tenantConnectionConfigStore,
        out TenantRuntimeOptionStore tenantRuntimeOptionStore,
        out ITenantRuntimeConfigProvider tenantRuntimeConfigProvider,
        out IEabpEventPublisher eventPublisher)
    {
        return CreateSut(
            out currentTenant,
            out tenantStore,
            out tenantConnectionConfigStore,
            out tenantRuntimeOptionStore,
            out _,
            out tenantRuntimeConfigProvider,
            out eventPublisher);
    }
}
