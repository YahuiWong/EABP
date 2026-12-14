using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.OpenIddictManagement.Domain.Models;

[SugarTable("sys_openiddict_client")]
public class OpenIddictClient
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string ClientId { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? ClientSecret { get; set; }

    public OpenIddictClientType ClientType { get; set; } = OpenIddictClientType.Confidential;

    [SugarColumn(IsNullable = true)]
    public string? RedirectUrisJson { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? PostLogoutRedirectUrisJson { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? PermissionsJson { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? AllowedScopesJson { get; set; }

    public bool AllowAuthorizationCode { get; set; } = true;

    public bool AllowClientCredentials { get; set; }

    public bool AllowPassword { get; set; }

    public bool AllowRefreshToken { get; set; } = true;

    public int AccessTokenLifetimeSeconds { get; set; } = 3600;

    public int RefreshTokenLifetimeSeconds { get; set; } = 2592000;

    public bool IsActive { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
