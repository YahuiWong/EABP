namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;

public class LdapAdTestConnectionInput
{
    public string Provider { get; set; } = "ldap";

    public string Server { get; set; } = string.Empty;

    public int Port { get; set; } = 389;

    public string Domain { get; set; } = string.Empty;

    public string BindDn { get; set; } = string.Empty;

    public string BindPassword { get; set; } = string.Empty;
}
