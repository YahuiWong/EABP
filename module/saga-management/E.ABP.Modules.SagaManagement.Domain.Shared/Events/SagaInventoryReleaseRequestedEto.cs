namespace E.ABP.Modules.SagaManagement.Domain.Shared.Events;

public class SagaInventoryReleaseRequestedEto
{
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
