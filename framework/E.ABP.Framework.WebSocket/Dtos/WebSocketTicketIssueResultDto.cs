namespace E.ABP.Framework.WebSocket.Dtos;

public class WebSocketTicketIssueResultDto
{
    public string Ticket { get; set; } = string.Empty;

    public int ExpiresInSeconds { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
