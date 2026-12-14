namespace E.ABP.Modules.SagaManagement.Application.Contracts.Dtos;

public class StartSagaInput
{
    public string OrderNumber { get; set; } = string.Empty;

    public string ProductCode { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public bool ForceReject { get; set; }
}
