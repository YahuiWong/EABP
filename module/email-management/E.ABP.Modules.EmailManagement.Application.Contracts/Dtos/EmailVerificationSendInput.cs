namespace E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;

public class EmailVerificationSendInput
{
    public string Email { get; set; } = string.Empty;

    public string Purpose { get; set; } = "register";
}
