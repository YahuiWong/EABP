using Dapr.Client;
using E.ABP.Modules.SagaManagement.Application.Options;
using E.ABP.Modules.SagaManagement.Domain.Shared;
using E.ABP.Modules.SagaManagement.Domain.Shared.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E.ABP.Modules.SagaManagement.Application.Services;

public class DaprSagaEventPublisher : ISagaEventPublisher
{
    private readonly DaprClient _daprClient;
    private readonly SagaDemoOptions _options;
    private readonly ILogger<DaprSagaEventPublisher> _logger;

    public DaprSagaEventPublisher(
        DaprClient daprClient,
        IOptions<SagaDemoOptions> options,
        ILogger<DaprSagaEventPublisher> logger)
    {
        _daprClient = daprClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishOrderCreatedAsync(SagaOrderCreatedEto eventData, CancellationToken cancellationToken = default)
    {
        await PublishAsync(SagaTopics.OrderCreated, eventData, cancellationToken);
    }

    public async Task PublishInventoryReleaseAsync(SagaInventoryReleaseRequestedEto eventData, CancellationToken cancellationToken = default)
    {
        await PublishAsync(SagaTopics.InventoryReleaseRequested, eventData, cancellationToken);
    }

    private async Task PublishAsync<TEvent>(string topic, TEvent eventData, CancellationToken cancellationToken)
        where TEvent : class
    {
        _logger.LogInformation(
            "Publishing saga event via Dapr. PubSub={PubSubName}, Topic={Topic}, EventType={EventType}",
            _options.PubSubName,
            topic,
            typeof(TEvent).Name);

        await _daprClient.PublishEventAsync(_options.PubSubName, topic, eventData, cancellationToken);
    }
}
