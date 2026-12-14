namespace E.ABP.Framework.Rbac.Domain.Shared.Caches;

public class ExternalOauthStateCacheItem
{
    public string Provider { get; set; } = string.Empty;

    public string Scene { get; set; } = string.Empty;

    public string RedirectUri { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}

public class ExternalOauthStateCacheKey
{
    public ExternalOauthStateCacheKey(string state)
    {
        State = state;
    }

    public string State { get; set; }

    public override string ToString()
    {
        return $"ExternalOauthState:{State}";
    }
}
