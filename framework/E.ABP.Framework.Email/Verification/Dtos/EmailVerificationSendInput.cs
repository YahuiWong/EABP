namespace E.ABP.Framework.Email.Verification.Dtos;

public class EmailVerificationSendInput
{
    public string Email { get; set; } = string.Empty;

    public string Purpose { get; set; } = "register";
}
