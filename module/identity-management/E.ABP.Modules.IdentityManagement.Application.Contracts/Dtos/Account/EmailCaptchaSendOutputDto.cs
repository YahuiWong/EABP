namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class EmailCaptchaSendOutputDto
{
    public string Email { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public int ExpiresInSeconds { get; set; }

    public string? DebugCode { get; set; }
}
