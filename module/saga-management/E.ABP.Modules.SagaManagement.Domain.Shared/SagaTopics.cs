namespace E.ABP.Modules.SagaManagement.Domain.Shared;

public static class SagaTopics
{
    public const string DefaultPubSub = "pubsub";

    public const string OrderCreated = "saga.order.created";

    public const string InventoryReserved = "saga.inventory.reserved";

    public const string InventoryRejected = "saga.inventory.rejected";

    public const string InventoryReleaseRequested = "saga.inventory.release";

    public const string InventoryCompensated = "saga.inventory.compensated";
}
