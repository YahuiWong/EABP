namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalOauthAuthorizeUrlOutputDto
{
    public string Provider { get; set; } = string.Empty;

    public string AuthorizeUrl { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public DateTime ExpireAt { get; set; }
}
