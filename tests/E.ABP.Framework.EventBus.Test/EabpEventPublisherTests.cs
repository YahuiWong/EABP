using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.Local;
using E.ABP.Framework.EventBus.Options;
using Xunit;

namespace E.ABP.Framework.EventBus.Test;

public class EabpEventPublisherTests
{
    [Fact]
    public async Task PublishAsync_Should_Use_LocalBus_When_Mode_Is_InMemory()
    {
        var localBus = Substitute.For<ILocalEventBus>();
        var distributedBus = Substitute.For<IDistributedEventBus>();
        var sut = CreateSut(localBus, distributedBus, new EabpEventBusOptions
        {
            Mode = EabpEventTransportMode.InMemory
        });

        var eventData = new DemoEvent { Value = "in-memory" };
        await sut.PublishAsync(eventData);

        await localBus.Received(1).PublishAsync(
            Arg.Is<DemoEvent>(x => x.Value == "in-memory"),
            Arg.Any<bool>());
        await distributedBus.DidNotReceive().PublishAsync(
            Arg.Any<DemoEvent>(),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    [Fact]
    public async Task PublishAsync_Should_Use_DistributedBus_When_Mode_Is_Mq()
    {
        var localBus = Substitute.For<ILocalEventBus>();
        var distributedBus = Substitute.For<IDistributedEventBus>();
        var sut = CreateSut(localBus, distributedBus, new EabpEventBusOptions
        {
            Mode = EabpEventTransportMode.Mq
        });

        var eventData = new DemoEvent { Value = "mq" };
        await sut.PublishAsync(eventData, onUnitOfWorkComplete: false);

        await distributedBus.Received(1).PublishAsync(
            Arg.Is<DemoEvent>(x => x.Value == "mq"),
            false,
            true);
        await localBus.DidNotReceive().PublishAsync(
            Arg.Any<DemoEvent>(),
            Arg.Any<bool>());
    }

    [Fact]
    public async Task PublishAsync_Should_Fallback_To_Local_When_Mq_Fails_And_Fallback_Enabled()
    {
        var localBus = Substitute.For<ILocalEventBus>();
        var distributedBus = Substitute.For<IDistributedEventBus>();
        distributedBus.PublishAsync(Arg.Any<DemoEvent>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("mq unavailable")));

        var sut = CreateSut(localBus, distributedBus, new EabpEventBusOptions
        {
            Mode = EabpEventTransportMode.Mq,
            FallbackToInMemoryWhenMqUnavailable = true
        });

        var eventData = new DemoEvent { Value = "fallback" };
        await sut.PublishAsync(eventData);

        await distributedBus.Received(1).PublishAsync(Arg.Any<DemoEvent>(), Arg.Any<bool>(), Arg.Any<bool>());
        await localBus.Received(1).PublishAsync(
            Arg.Is<DemoEvent>(x => x.Value == "fallback"),
            Arg.Any<bool>());
    }

    [Fact]
    public async Task PublishAsync_Should_Throw_When_Mq_Fails_And_Fallback_Disabled()
    {
        var localBus = Substitute.For<ILocalEventBus>();
        var distributedBus = Substitute.For<IDistributedEventBus>();
        distributedBus.PublishAsync(Arg.Any<DemoEvent>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.FromException(new InvalidOperationException("mq unavailable")));

        var sut = CreateSut(localBus, distributedBus, new EabpEventBusOptions
        {
            Mode = EabpEventTransportMode.Mq,
            FallbackToInMemoryWhenMqUnavailable = false
        });

        var act = () => sut.PublishAsync(new DemoEvent { Value = "throw" });
        await Should.ThrowAsync<InvalidOperationException>(act);
    }

    [Theory]
    [InlineData("Mq", EabpEventTransportMode.Mq)]
    [InlineData("RabbitMQ", EabpEventTransportMode.RabbitMq)]
    [InlineData("rabbitmq", EabpEventTransportMode.RabbitMq)]
    public void TransportMode_Should_Parse_Both_Mq_And_RabbitMq_Aliases(string rawValue, EabpEventTransportMode expected)
    {
        var parsed = Enum.TryParse<EabpEventTransportMode>(rawValue, ignoreCase: true, out var mode);

        parsed.ShouldBeTrue();
        mode.ShouldBe(expected);
    }

    private static EabpEventPublisher CreateSut(
        ILocalEventBus localEventBus,
        IDistributedEventBus distributedEventBus,
        EabpEventBusOptions options)
    {
        return new EabpEventPublisher(
            localEventBus,
            distributedEventBus,
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<EabpEventPublisher>.Instance);
    }

    private class DemoEvent
    {
        public string Value { get; set; } = string.Empty;
    }
}
