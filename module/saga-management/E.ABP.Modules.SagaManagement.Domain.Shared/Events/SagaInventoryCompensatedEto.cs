namespace E.ABP.Modules.SagaManagement.Domain.Shared.Events;

public class SagaInventoryCompensatedEto
{
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string ReferenceId { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
