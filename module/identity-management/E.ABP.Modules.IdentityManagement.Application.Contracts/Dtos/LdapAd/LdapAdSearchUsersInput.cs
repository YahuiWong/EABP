namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;

public class LdapAdSearchUsersInput
{
    public string Keyword { get; set; } = string.Empty;

    public int MaxResultCount { get; set; } = 10;
}
