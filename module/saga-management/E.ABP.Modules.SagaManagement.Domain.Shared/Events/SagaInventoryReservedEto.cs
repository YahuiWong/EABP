namespace E.ABP.Modules.SagaManagement.Domain.Shared.Events;

public class SagaInventoryReservedEto
{
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string ReservationId { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
