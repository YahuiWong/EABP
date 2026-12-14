namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalOauthAuthorizeUrlInputDto
{
    public string Provider { get; set; } = string.Empty;

    public string RedirectUri { get; set; } = string.Empty;

    public string Scene { get; set; } = "login";
}
