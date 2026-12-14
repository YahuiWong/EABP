namespace E.ABP.Framework.EventBus.Options;

public class EabpEventBusOptions
{
    public EabpEventTransportMode Mode { get; set; } = EabpEventTransportMode.InMemory;

    public bool FallbackToInMemoryWhenMqUnavailable { get; set; } = true;
}

public enum EabpEventTransportMode
{
    InMemory = 0,
    Mq = 1,
    RabbitMq = 1
}
