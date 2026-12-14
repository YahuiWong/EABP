namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;

public class LdapAdAuthenticationResultDto
{
    public string Account { get; set; } = string.Empty;

    public string LocalUserNameCandidate { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PrincipalName { get; set; } = string.Empty;

    public string DistinguishedName { get; set; } = string.Empty;

    public bool AutoCreateUser { get; set; }

    public string DefaultRoleCode { get; set; } = string.Empty;

    public Guid? LocalUserId { get; set; }

    public string LocalUserName { get; set; } = string.Empty;
}
