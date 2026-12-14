using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;

public class UpsertOpenIddictClientInput
{
    public Guid? Id { get; set; }

    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string? ClientSecret { get; set; }

    public OpenIddictClientType ClientType { get; set; } = OpenIddictClientType.Confidential;

    public List<string>? RedirectUris { get; set; }

    public List<string>? PostLogoutRedirectUris { get; set; }

    public List<string>? Permissions { get; set; }

    public List<string>? AllowedScopes { get; set; }

    public bool AllowAuthorizationCode { get; set; } = true;

    public bool AllowClientCredentials { get; set; }

    public bool AllowPassword { get; set; }

    public bool AllowRefreshToken { get; set; } = true;

    public int AccessTokenLifetimeSeconds { get; set; } = 3600;

    public int RefreshTokenLifetimeSeconds { get; set; } = 2592000;

    public bool IsActive { get; set; } = true;
}
