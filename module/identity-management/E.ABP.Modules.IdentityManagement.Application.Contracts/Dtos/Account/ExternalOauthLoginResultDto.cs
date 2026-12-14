namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class ExternalOauthLoginResultDto
{
    public bool IsBound { get; set; }

    public string Provider { get; set; } = string.Empty;

    public string ProviderUserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public Guid? UserId { get; set; }

    public string? Token { get; set; }

    public string? RefreshToken { get; set; }

    public string? PendingBindingTicket { get; set; }
}
