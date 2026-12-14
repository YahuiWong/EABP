using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Modules.TenantManagement.Application.Services;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using NSubstitute;
using Shouldly;

namespace E.ABP.Modules.TenantManagement.Application.Test;

public class TenantDbMigrationSyncEventHandlerTests
{
    [Fact]
    public async Task Progress_Event_Should_Transition_Record_To_Running()
    {
        var requestId = Guid.NewGuid();
        var store = Substitute.For<ITenantDbMigrationSyncRecordStore>();
        var record = new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Status = "Pending",
            RequestedAt = DateTime.UtcNow.AddMinutes(-1)
        };
        store.FindByRequestAndServiceAsync(requestId, "cms").Returns(record);
        var sut = new TenantDbMigrationSyncEventHandler(store);

        await sut.HandleEventAsync(new TenantDbMigrationProgressEto
        {
            RequestId = requestId,
            TenantId = record.TenantId,
            ServiceName = "cms",
            Stage = "CodeFirst",
            Message = "started",
            OccurredAt = DateTimeOffset.UtcNow
        });

        record.Status.ShouldBe("Running");
        record.LastStage.ShouldBe("CodeFirst");
        record.LastMessage.ShouldBe("started");
        await store.Received(1).UpdateAsync(record);
    }

    [Fact]
    public async Task Completed_Event_Should_Set_Final_Succeeded_State()
    {
        var requestId = Guid.NewGuid();
        var store = Substitute.For<ITenantDbMigrationSyncRecordStore>();
        var record = new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            TargetVersion = "v2",
            Status = "Running",
            RequestedAt = DateTime.UtcNow.AddMinutes(-2)
        };
        store.FindByRequestAndServiceAsync(requestId, "cms").Returns(record);
        var sut = new TenantDbMigrationSyncEventHandler(store);

        await sut.HandleEventAsync(new TenantDbMigrationCompletedEto
        {
            RequestId = requestId,
            TenantId = record.TenantId,
            ServiceName = "cms",
            AppliedScriptCount = 2,
            AppliedSeedCount = 1,
            CompletedAt = DateTimeOffset.UtcNow
        });

        record.Status.ShouldBe("Succeeded");
        record.CurrentVersion.ShouldBe("v2");
        record.LastError.ShouldBeNull();
        await store.Received(1).UpdateAsync(record);
    }

    [Fact]
    public async Task Failed_Event_Should_Not_Override_Already_Succeeded_Record()
    {
        var requestId = Guid.NewGuid();
        var store = Substitute.For<ITenantDbMigrationSyncRecordStore>();
        var record = new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Status = "Succeeded"
        };
        store.FindByRequestAndServiceAsync(requestId, "cms").Returns(record);
        var sut = new TenantDbMigrationSyncEventHandler(store);

        await sut.HandleEventAsync(new TenantDbMigrationFailedEto
        {
            RequestId = requestId,
            TenantId = record.TenantId,
            ServiceName = "cms",
            ErrorMessage = "simulated error",
            FailedAt = DateTimeOffset.UtcNow
        });

        await store.DidNotReceive().UpdateAsync(Arg.Any<TenantDbMigrationSyncRecord>());
    }

    [Fact]
    public async Task Failed_Event_Should_Truncate_Error_Message_To_Column_Size()
    {
        var requestId = Guid.NewGuid();
        var store = Substitute.For<ITenantDbMigrationSyncRecordStore>();
        var record = new TenantDbMigrationSyncRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Status = "Running"
        };
        store.FindByRequestAndServiceAsync(requestId, "cms").Returns(record);
        var sut = new TenantDbMigrationSyncEventHandler(store);
        var longMessage = new string('x', 512);

        await sut.HandleEventAsync(new TenantDbMigrationFailedEto
        {
            RequestId = requestId,
            TenantId = record.TenantId,
            ServiceName = "cms",
            ErrorMessage = longMessage,
            FailedAt = DateTimeOffset.UtcNow
        });

        record.Status.ShouldBe("Failed");
        record.LastError.ShouldNotBeNull();
        record.LastError!.Length.ShouldBe(255);
        record.LastMessage.ShouldBe(record.LastError);
        await store.Received(1).UpdateAsync(record);
    }
}
