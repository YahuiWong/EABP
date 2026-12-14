namespace E.ABP.Modules.SagaManagement.Domain.Shared.Events;

public class SagaOrderCreatedEto
{
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public bool ForceReject { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
