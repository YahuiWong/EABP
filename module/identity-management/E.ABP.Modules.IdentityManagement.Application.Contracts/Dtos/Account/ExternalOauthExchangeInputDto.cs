namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalOauthExchangeInputDto
{
    public string Provider { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string RedirectUri { get; set; } = string.Empty;
}
