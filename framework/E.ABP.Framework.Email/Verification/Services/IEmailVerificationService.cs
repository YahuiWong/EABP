using E.ABP.Framework.Email.Verification.Dtos;

namespace E.ABP.Framework.Email.Verification.Services;

public interface IEmailVerificationService
{
    Task<EmailVerificationSendOutput> SendVerificationCodeAsync(EmailVerificationSendInput input);
}
