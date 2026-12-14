namespace E.ABP.Framework.WebSocket.Caches;

public class WebSocketTicketCacheItem
{
    public Guid? UserId { get; set; }

    public Guid? TenantId { get; set; }

    public List<string> Roles { get; set; } = [];

    public string Username { get; set; } = string.Empty;

    public string? Ipaddr { get; set; }

    public string? LoginLocation { get; set; }

    public string? Browser { get; set; }

    public string? Os { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}

public class WebSocketTicketCacheKey
{
    public WebSocketTicketCacheKey(string ticket)
    {
        Ticket = ticket;
    }

    public string Ticket { get; set; }

    public override string ToString()
    {
        return $"WebSocketTicket:{Ticket}";
    }
}
