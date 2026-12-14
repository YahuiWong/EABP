namespace E.ABP.Modules.EmailManagement.Application.Options;

public class EmailManagementOptions
{
    public int VerificationCodeExpireSeconds { get; set; } = 600;

    public int SendCooldownSeconds { get; set; } = 60;
}
