using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.Local;
using E.ABP.Framework.EventBus.Options;

namespace E.ABP.Framework.EventBus;

public class EabpEventPublisher : IEabpEventPublisher
{
    private readonly ILocalEventBus _localEventBus;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly EabpEventBusOptions _options;
    private readonly ILogger<EabpEventPublisher> _logger;

    public EabpEventPublisher(
        ILocalEventBus localEventBus,
        IDistributedEventBus distributedEventBus,
        IOptions<EabpEventBusOptions> options,
        ILogger<EabpEventPublisher> logger)
    {
        _localEventBus = localEventBus;
        _distributedEventBus = distributedEventBus;
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(
        TEvent eventData,
        bool onUnitOfWorkComplete = true,
        CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (_options.Mode == EabpEventTransportMode.InMemory)
        {
            await _localEventBus.PublishAsync(eventData, onUnitOfWorkComplete);
            return;
        }

        try
        {
            await _distributedEventBus.PublishAsync(eventData, onUnitOfWorkComplete, useOutbox: true);
        }
        catch (Exception ex) when (_options.FallbackToInMemoryWhenMqUnavailable)
        {
            _logger.LogWarning(ex, "MQ 事件发布失败，已回退为内存事件。eventType={EventType}", typeof(TEvent).FullName);
            await _localEventBus.PublishAsync(eventData, onUnitOfWorkComplete);
        }
    }
}
