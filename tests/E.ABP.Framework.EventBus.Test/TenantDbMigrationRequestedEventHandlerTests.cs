using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.DbMigrator.Handlers;
using E.ABP.Framework.DbMigrator.Services;
using E.ABP.Framework.EventBus;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace E.ABP.Framework.EventBus.Test;

public class TenantDbMigrationRequestedEventHandlerTests
{
    [Fact]
    public async Task HandleEventAsync_Should_Process_Same_Request_Only_Once()
    {
        var orchestrator = Substitute.For<ITenantDbMigrationOrchestrator>();
        orchestrator.ExecuteAsync(Arg.Any<TenantDbMigrationRequestedEto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new TenantDbMigrationExecutionResult()));

        var publisher = Substitute.For<IEabpEventPublisher>();
        var handler = new TenantDbMigrationRequestedEventHandler(
            orchestrator,
            publisher,
            NullLogger<TenantDbMigrationRequestedEventHandler>.Instance);

        var requestId = Guid.NewGuid();
        var eto = new TenantDbMigrationRequestedEto
        {
            RequestId = requestId,
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = DbMigrationMode.All
        };

        await handler.HandleEventAsync(eto);
        await handler.HandleEventAsync(eto);

        await orchestrator.Received(1).ExecuteAsync(
            Arg.Is<TenantDbMigrationRequestedEto>(x => x.RequestId == requestId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleEventAsync_Should_Process_Different_Requests()
    {
        var orchestrator = Substitute.For<ITenantDbMigrationOrchestrator>();
        orchestrator.ExecuteAsync(Arg.Any<TenantDbMigrationRequestedEto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new TenantDbMigrationExecutionResult()));

        var publisher = Substitute.For<IEabpEventPublisher>();
        var handler = new TenantDbMigrationRequestedEventHandler(
            orchestrator,
            publisher,
            NullLogger<TenantDbMigrationRequestedEventHandler>.Instance);

        await handler.HandleEventAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = DbMigrationMode.All
        });

        await handler.HandleEventAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = DbMigrationMode.All
        });

        await orchestrator.Received(2).ExecuteAsync(
            Arg.Any<TenantDbMigrationRequestedEto>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleEventAsync_Should_Include_CurrentVersion_In_Completed_Event()
    {
        var orchestrator = Substitute.For<ITenantDbMigrationOrchestrator>();
        orchestrator.ExecuteAsync(Arg.Any<TenantDbMigrationRequestedEto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new TenantDbMigrationExecutionResult
            {
                AppliedScriptCount = 1,
                AppliedSeedCount = 2,
                CurrentVersion = "2026.03.10.1"
            }));

        var publisher = Substitute.For<IEabpEventPublisher>();
        var handler = new TenantDbMigrationRequestedEventHandler(
            orchestrator,
            publisher,
            NullLogger<TenantDbMigrationRequestedEventHandler>.Instance);

        await handler.HandleEventAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = DbMigrationMode.All
        });

        await publisher.Received().PublishAsync(
            Arg.Is<TenantDbMigrationCompletedEto>(x =>
                x.CurrentVersion == "2026.03.10.1" &&
                x.AppliedScriptCount == 1 &&
                x.AppliedSeedCount == 2),
            false,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleEventAsync_Should_Not_Publish_Completed_When_Execution_Skipped()
    {
        var orchestrator = Substitute.For<ITenantDbMigrationOrchestrator>();
        orchestrator.ExecuteAsync(Arg.Any<TenantDbMigrationRequestedEto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new TenantDbMigrationExecutionResult
            {
                Skipped = true
            }));

        var publisher = Substitute.For<IEabpEventPublisher>();
        var handler = new TenantDbMigrationRequestedEventHandler(
            orchestrator,
            publisher,
            NullLogger<TenantDbMigrationRequestedEventHandler>.Instance);

        await handler.HandleEventAsync(new TenantDbMigrationRequestedEto
        {
            RequestId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ServiceName = "cms",
            Mode = DbMigrationMode.All
        });

        await publisher.DidNotReceive().PublishAsync(
            Arg.Any<TenantDbMigrationCompletedEto>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }
}
