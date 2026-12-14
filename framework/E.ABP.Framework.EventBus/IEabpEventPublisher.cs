namespace E.ABP.Framework.EventBus;

public interface IEabpEventPublisher
{
    Task PublishAsync<TEvent>(TEvent eventData, bool onUnitOfWorkComplete = true, CancellationToken cancellationToken = default)
        where TEvent : class;
}
