namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalBindingInputDto
{
    public string Provider { get; set; } = string.Empty;

    public string ProviderUserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }
}
