namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;

public class LdapAdTestConnectionOutputDto
{
    public bool IsReachable { get; set; }

    public bool IsBindValidated { get; set; }

    public string ResolvedHost { get; set; } = string.Empty;

    public int Port { get; set; }

    public long LatencyMs { get; set; }

    public string Message { get; set; } = string.Empty;
}
