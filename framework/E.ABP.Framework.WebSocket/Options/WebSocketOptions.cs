namespace E.ABP.Framework.WebSocket.Options;

public class WebSocketOptions
{
    public string Path { get; set; } = "/ws";

    public int TicketExpireSeconds { get; set; } = 120;

    public int KeepAliveIntervalSeconds { get; set; } = 30;

    public string? PublicWsUrl { get; set; }

    public string ForceOutMessage { get; set; } = "你已被强制退出！";
}
