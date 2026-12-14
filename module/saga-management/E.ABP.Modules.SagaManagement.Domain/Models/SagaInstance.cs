using E.ABP.Modules.SagaManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.SagaManagement.Domain.Models;

[SugarTable("sys_saga_instance")]
public class SagaInstance
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid SagaId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public SagaLifecycleStatus Status { get; set; } = SagaLifecycleStatus.Pending;

    [SugarColumn(IsJson = true)]
    public List<SagaStep> Steps { get; set; } = [];

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;

    public void AddStep(string name, string message)
    {
        Steps.Add(new SagaStep
        {
            Name = name,
            Message = message,
            CreationTime = DateTime.UtcNow
        });

        LastModificationTime = DateTime.UtcNow;
    }
}
