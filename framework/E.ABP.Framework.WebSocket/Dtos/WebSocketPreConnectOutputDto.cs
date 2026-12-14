namespace E.ABP.Framework.WebSocket.Dtos;

public class WebSocketPreConnectOutputDto
{
    public string Ticket { get; set; } = string.Empty;

    public string WsUrl { get; set; } = string.Empty;

    public int ExpiresInSeconds { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
