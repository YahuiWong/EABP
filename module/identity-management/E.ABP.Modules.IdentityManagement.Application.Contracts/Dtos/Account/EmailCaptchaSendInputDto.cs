namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

public class EmailCaptchaSendInputDto
{
    public string Email { get; set; } = string.Empty;

    public string Purpose { get; set; } = "register";
}
