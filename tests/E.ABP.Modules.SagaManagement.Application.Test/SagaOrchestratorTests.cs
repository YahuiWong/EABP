using E.ABP.Modules.SagaManagement.Application.Services;
using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;

namespace E.ABP.Modules.SagaManagement.Application.Test;

public class SagaOrchestratorTests
{
    [Fact]
    public async Task HandleInventoryReservedAsync_Should_Mark_Completed()
    {
        var store = new InMemorySagaStateStore();
        var state = CreateState();
        await store.UpsertAsync(state);

        var orchestrator = new SagaOrchestrator(
            store,
            Substitute.For<ISagaEventPublisher>(),
            NullLogger<SagaOrchestrator>.Instance);

        await orchestrator.HandleInventoryReservedAsync(new SagaInventoryReservedEto
        {
            SagaId = state.SagaId,
            OrderNumber = state.OrderNumber,
            ReservationId = "R-1"
        });

        var updated = await store.FindAsync(state.SagaId);
        updated.ShouldNotBeNull();
        updated!.Status.ShouldBe(SagaLifecycleStatus.Completed);
        updated.Steps.Any(x => x.Name == "InventoryReserved").ShouldBeTrue();
    }

    [Fact]
    public async Task HandleInventoryRejectedAsync_Should_Request_Compensation()
    {
        var store = new InMemorySagaStateStore();
        var state = CreateState();
        await store.UpsertAsync(state);

        var publisher = Substitute.For<ISagaEventPublisher>();
        var orchestrator = new SagaOrchestrator(
            store,
            publisher,
            NullLogger<SagaOrchestrator>.Instance);

        await orchestrator.HandleInventoryRejectedAsync(new SagaInventoryRejectedEto
        {
            SagaId = state.SagaId,
            OrderNumber = state.OrderNumber,
            Reason = "Stock not enough"
        });

        var updated = await store.FindAsync(state.SagaId);
        updated.ShouldNotBeNull();
        updated!.Status.ShouldBe(SagaLifecycleStatus.Compensating);
        updated.Steps.Any(x => x.Name == "CompensationRequested").ShouldBeTrue();

        await publisher.Received(1).PublishInventoryReleaseAsync(
            Arg.Is<SagaInventoryReleaseRequestedEto>(x =>
                x.SagaId == state.SagaId &&
                x.OrderNumber == state.OrderNumber &&
                x.Reason == "Stock not enough"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleInventoryCompensatedAsync_Should_Mark_Compensated()
    {
        var store = new InMemorySagaStateStore();
        var state = CreateState();
        state.Status = SagaLifecycleStatus.Compensating;
        await store.UpsertAsync(state);

        var orchestrator = new SagaOrchestrator(
            store,
            Substitute.For<ISagaEventPublisher>(),
            NullLogger<SagaOrchestrator>.Instance);

        await orchestrator.HandleInventoryCompensatedAsync(new SagaInventoryCompensatedEto
        {
            SagaId = state.SagaId,
            OrderNumber = state.OrderNumber,
            ReferenceId = "CMP-1"
        });

        var updated = await store.FindAsync(state.SagaId);
        updated.ShouldNotBeNull();
        updated!.Status.ShouldBe(SagaLifecycleStatus.Compensated);
        updated.Steps.Any(x => x.Name == "InventoryCompensated").ShouldBeTrue();
    }

    private static SagaInstance CreateState()
    {
        var state = new SagaInstance
        {
            SagaId = Guid.NewGuid(),
            OrderNumber = "SO-2001",
            ProductCode = "SKU-2",
            Quantity = 1,
            Status = SagaLifecycleStatus.Processing
        };

        state.AddStep("SagaStarted", "Started for tests.");
        return state;
    }
}
