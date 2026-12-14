namespace E.ABP.Modules.EmailManagement.Domain.Models;

public class EmailSendMessage
{
    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsHtml { get; set; } = true;
}
