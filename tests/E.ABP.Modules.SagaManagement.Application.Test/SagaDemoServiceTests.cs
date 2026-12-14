using E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SagaManagement.Application.Services;
using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using NSubstitute;
using Shouldly;

namespace E.ABP.Modules.SagaManagement.Application.Test;

public class SagaDemoServiceTests
{
    [Fact]
    public async Task StartAsync_Should_Create_Saga_And_Publish_OrderCreated()
    {
        var store = new InMemorySagaStateStore();
        var publisher = Substitute.For<ISagaEventPublisher>();
        var service = new SagaDemoService(store, publisher);

        var result = await service.StartAsync(new StartSagaInput
        {
            OrderNumber = "SO-1001",
            ProductCode = "SKU-1",
            Quantity = 2,
            ForceReject = false
        });

        result.SagaId.ShouldNotBe(Guid.Empty);
        result.Status.ShouldBe(SagaLifecycleStatus.Processing);
        result.Steps.Any(x => x.Name == "OrderCreatedPublished").ShouldBeTrue();

        await publisher.Received(1).PublishOrderCreatedAsync(
            Arg.Is<SagaOrderCreatedEto>(x =>
                x.SagaId == result.SagaId &&
                x.OrderNumber == "SO-1001" &&
                x.ProductCode == "SKU-1" &&
                x.Quantity == 2 &&
                x.ForceReject == false),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_Should_Throw_When_Quantity_Is_Invalid()
    {
        var service = new SagaDemoService(new InMemorySagaStateStore(), Substitute.For<ISagaEventPublisher>());

        await Should.ThrowAsync<UserFriendlyException>(() => service.StartAsync(new StartSagaInput
        {
            OrderNumber = "SO-ERROR",
            ProductCode = "SKU-ERROR",
            Quantity = 0
        }));
    }
}
