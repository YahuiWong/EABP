namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalBindingCheckOutputDto
{
    public bool Exists { get; set; }

    public Guid? UserId { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string ProviderUserId { get; set; } = string.Empty;
}
