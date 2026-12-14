namespace E.ABP.Modules.SagaManagement.Domain.Models;

public class SagaStep
{
    public string Name { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
