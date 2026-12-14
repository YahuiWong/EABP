namespace E.ABP.Framework.Rbac.Domain.Shared.Caches;

public class ExternalPendingBindingCacheItem
{
    public string Provider { get; set; } = string.Empty;

    public string ProviderUserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}

public class ExternalPendingBindingCacheKey
{
    public ExternalPendingBindingCacheKey(string ticket)
    {
        Ticket = ticket;
    }

    public string Ticket { get; set; }

    public override string ToString()
    {
        return $"ExternalPendingBinding:{Ticket}";
    }
}
