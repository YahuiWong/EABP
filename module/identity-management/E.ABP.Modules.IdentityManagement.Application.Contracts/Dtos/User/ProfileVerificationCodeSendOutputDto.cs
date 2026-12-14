namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;

public class ProfileVerificationCodeSendOutputDto
{
    public string Target { get; set; } = string.Empty;

    public string Purpose { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public int ExpiresInSeconds { get; set; }

    public string? DebugCode { get; set; }
}
