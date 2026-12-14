using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;

public class SagaStateDto
{
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public SagaLifecycleStatus Status { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime LastModificationTime { get; set; }

    public IReadOnlyList<SagaStepDto> Steps { get; set; } = [];
}
