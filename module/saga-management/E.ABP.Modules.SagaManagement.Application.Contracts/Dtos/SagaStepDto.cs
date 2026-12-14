namespace E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;

public class SagaStepDto
{
    public string Name { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }
}
