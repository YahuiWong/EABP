using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts.Dtos;

public class OpenIddictClientDto
{
    public Guid Id { get; set; }

    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public OpenIddictClientType ClientType { get; set; }

    public List<string> RedirectUris { get; set; } = [];

    public List<string> PostLogoutRedirectUris { get; set; } = [];

    public List<string> Permissions { get; set; } = [];

    public List<string> AllowedScopes { get; set; } = [];

    public bool AllowAuthorizationCode { get; set; }

    public bool AllowClientCredentials { get; set; }

    public bool AllowPassword { get; set; }

    public bool AllowRefreshToken { get; set; }

    public int AccessTokenLifetimeSeconds { get; set; }

    public int RefreshTokenLifetimeSeconds { get; set; }

    public bool IsActive { get; set; }

    public DateTime LastModificationTime { get; set; }
}
