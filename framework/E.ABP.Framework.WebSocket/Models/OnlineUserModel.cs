namespace E.ABP.Framework.WebSocket.Models;

public class OnlineUserModel
{
    public OnlineUserModel()
    {
    }

    public OnlineUserModel(string connnectionId)
    {
        ConnnectionId = connnectionId;
    }

    public string? ConnnectionId { get; }

    public Guid? UserId { get; set; }

    public Guid? TenantId { get; set; }

    public List<string> Roles { get; set; } = [];

    public string? Username { get; set; }

    public DateTime LoginTime { get; set; }

    public string? Ipaddr { get; set; }

    public string? LoginLocation { get; set; }

    public string? Os { get; set; }

    public string? Browser { get; set; }
}
