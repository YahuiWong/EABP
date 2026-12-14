namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantConnectionValidationOutputDto
{
    public bool IsValid { get; set; }

    public string? Message { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string ConnectionName { get; set; } = "Default";

    public string? DbType { get; set; }
}
