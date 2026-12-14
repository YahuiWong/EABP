namespace E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;

public class EmailVerificationValidateInput
{
    public string Email { get; set; } = string.Empty;

    public string Purpose { get; set; } = "register";

    public string Code { get; set; } = string.Empty;
}
