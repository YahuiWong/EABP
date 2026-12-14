namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalBindingOutputDto
{
    public string Provider { get; set; } = string.Empty;

    public string ProviderUserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public Guid? UserId { get; set; }

    public DateTime? BindTime { get; set; }
}
